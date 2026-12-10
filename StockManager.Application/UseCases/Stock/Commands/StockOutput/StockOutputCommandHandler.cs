using MediatR;
using StockManager.Application.Common;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Stock.Commands.StockOutput;

public class StockOutputCommandHandler : IRequestHandler<StockOutputCommand, Result>
{
    private readonly IProductRepository _productRepository;
    private readonly IProductBatchRepository _productBatchRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StockOutputCommandHandler(
        IProductRepository productRepository,
        IProductBatchRepository productBatchRepository,
        IStockMovementRepository stockMovementRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _productBatchRepository = productBatchRepository;
        _stockMovementRepository = stockMovementRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(StockOutputCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty)
            return Result.Failure("Usuário não identificado.", "UNAUTHORIZED");

        var product = await _productRepository.GetByIdAsync(request.Dto.ProductId, cancellationToken);
        if (product == null || !product.Active)
            return Result.Failure("Produto não encontrado.", "NOT_FOUND");

        // Apenas lotes com saldo e dentro da validade, ordenados por vencimento (FEFO).
        var availableBatches = (await _productBatchRepository
            .GetAvailableBatchesByProductIdAsync(request.Dto.ProductId, cancellationToken))
            .ToList();
        var totalAvailableStock = availableBatches.Sum(x => x.Quantity);

        if (totalAvailableStock < request.Dto.Quantity)
        {
            return Result.Failure(
                $"Estoque insuficiente. Quantidade solicitada: {request.Dto.Quantity}, quantidade disponível (lotes não vencidos): {totalAvailableStock}",
                "INSUFFICIENT_STOCK");
        }

        var remainingQuantityToOutput = request.Dto.Quantity;

        foreach (var batch in availableBatches)
        {
            if (remainingQuantityToOutput <= 0) break;

            var quantityTakenFromBatch = Math.Min(batch.Quantity, remainingQuantityToOutput);

            batch.Quantity -= quantityTakenFromBatch;
            batch.UpdatedAt = DateTime.UtcNow;
            batch.UpdatedBy = request.UserId;
            remainingQuantityToOutput -= quantityTakenFromBatch;

            _productBatchRepository.Update(batch);

            await _stockMovementRepository.AddAsync(new StockMovement
            {
                ProductBatchId = batch.Id,
                Type = MovementType.Output,
                Quantity = quantityTakenFromBatch,
                UserId = request.UserId,
                CreatedBy = request.UserId,
                Observation = request.Dto.Observation ?? string.Empty
            }, cancellationToken);
        }

        // Se outra requisição alterou algum desses lotes no meio do caminho, o RowVersion
        // faz o SaveChanges falhar e o UnitOfWork converte em ConflictException (HTTP 409).
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
