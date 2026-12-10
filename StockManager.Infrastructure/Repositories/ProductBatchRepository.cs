using Microsoft.EntityFrameworkCore;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Infrastructure.Context;

namespace StockManager.Infrastructure.Repositories;

public class ProductBatchRepository : BaseRepository<ProductBatch>, IProductBatchRepository
{
    public ProductBatchRepository(StockManagerDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<ProductBatch>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return await DbSet.Where(x => x.ProductId == productId).ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProductBatch>> GetAvailableBatchesByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        return await DbSet.Where(x => x.ProductId == productId && x.Quantity > 0 && x.ExpirationDate >= today)
            .OrderBy(x => x.ExpirationDate) // FEFO: lote mais próximo do vencimento sai primeiro
            .ThenBy(x => x.EntryDate)       // Em empate, o lote mais antigo
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, int>> GetStockByProductIdsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, int>();

        return await DbSet
            .AsNoTracking()
            .Where(x => ids.Contains(x.ProductId))
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Total = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Total, cancellationToken);
    }
}
