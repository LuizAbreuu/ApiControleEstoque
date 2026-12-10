using MediatR;
using StockManager.Application.Common;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Stock.Commands.StockEntry;

public class StockEntryCommandHandler : IRequestHandler<StockEntryCommand, Result>
{
    private readonly IProductRepository _productRepository;
    private readonly IProductBatchRepository _productBatchRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StockEntryCommandHandler(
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

    public async Task<Result> Handle(StockEntryCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty)
            return Result.Failure("Usuário não identificado.", "UNAUTHORIZED");

        var product = await _productRepository.GetByIdAsync(request.Dto.ProductId, cancellationToken);
        if (product == null || !product.Active)
            return Result.Failure("Produto não encontrado.", "NOT_FOUND");

        var batchNumber = request.Dto.BatchNumber.Trim();
        var expirationDate = request.Dto.ExpirationDate.Date;

        var existingBatches = await _productBatchRepository.GetByProductIdAsync(request.Dto.ProductId, cancellationToken);
        var batch = existingBatches.FirstOrDefault(x => x.BatchNumber == batchNumber);

        if (batch != null)
        {
            // Um mesmo lote não pode ter duas validades diferentes.
            if (batch.ExpirationDate.Date != expirationDate)
            {
                return Result.Failure(
                    $"O lote '{batchNumber}' já existe com validade {batch.ExpirationDate:dd/MM/yyyy}. Use outro número de lote ou a mesma validade.",
                    "BATCH_EXPIRATION_MISMATCH");
            }

            batch.Quantity += request.Dto.Quantity;
            batch.UpdatedAt = DateTime.UtcNow;
            batch.UpdatedBy = request.UserId;
            _productBatchRepository.Update(batch);
        }
        else
        {
            batch = new ProductBatch
            {
                ProductId = request.Dto.ProductId,
                BatchNumber = batchNumber,
                Quantity = request.Dto.Quantity,
                ExpirationDate = expirationDate,
                EntryDate = DateTime.UtcNow,
                CreatedBy = request.UserId
            };
            await _productBatchRepository.AddAsync(batch, cancellationToken);
        }

        await _stockMovementRepository.AddAsync(new StockMovement
        {
            ProductBatchId = batch.Id,
            Type = MovementType.Entry,
            Quantity = request.Dto.Quantity,
            UserId = request.UserId,
            CreatedBy = request.UserId,
            Observation = request.Dto.Observation ?? string.Empty
        }, cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
