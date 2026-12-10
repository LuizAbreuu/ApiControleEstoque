using MediatR;
using StockManager.Application.Common;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Exceptions;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Stock.Commands.StockOutput;

public class StockOutputCommandHandler : IRequestHandler<StockOutputCommand, Result>
{
    /// <summary>Total de tentativas quando outra saída altera os mesmos lotes ao mesmo tempo.</summary>
    public const int MaxAttempts = 5;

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

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await TryOutputAsync(request, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                // Outra saída gravou nos mesmos lotes entre a nossa leitura e a gravação.
                // Descarta o que foi montado e refaz tudo com os saldos atualizados: se o
                // estoque acabou nesse meio tempo, a nova tentativa devolve INSUFFICIENT_STOCK.
                _unitOfWork.DiscardChanges();
                await Task.Delay(RetryDelay(attempt), cancellationToken);
            }
        }
    }

    /// <summary>
    /// Espera exponencial com variação aleatória (jitter), para que as requisições
    /// concorrentes não voltem a colidir todas no mesmo instante.
    /// </summary>
    private static TimeSpan RetryDelay(int attempt) =>
        TimeSpan.FromMilliseconds(Random.Shared.Next(10, 50) * (1 << (attempt - 1)));

    private async Task<Result> TryOutputAsync(StockOutputCommand request, CancellationToken cancellationToken)
    {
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

        // Se outra requisição alterou algum desses lotes no meio do caminho, o RowVersion faz o
        // SaveChanges falhar com ConcurrencyConflictException, tratada pelo retry em Handle.
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
