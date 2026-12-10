using StockManager.Domain.Entities;

namespace StockManager.Domain.Interfaces.Repositories;

public interface IProductBatchRepository : IBaseRepository<ProductBatch>
{
    Task<IEnumerable<ProductBatch>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProductBatch>> GetAvailableBatchesByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retorna o estoque total (soma dos lotes) de cada produto informado em uma única consulta.
    /// </summary>
    Task<Dictionary<Guid, int>> GetStockByProductIdsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);
}
