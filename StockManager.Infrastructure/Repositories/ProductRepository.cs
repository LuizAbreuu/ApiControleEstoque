using Microsoft.EntityFrameworkCore;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Domain.Models;
using StockManager.Infrastructure.Context;

namespace StockManager.Infrastructure.Repositories;

public class ProductRepository : BaseRepository<Product>, IProductRepository
{
    public ProductRepository(StockManagerDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<bool> ExistsBySkuOrBarcodeAsync(string sku, string barcode, Guid? ignoreProductId = null, CancellationToken cancellationToken = default)
    {
        // IgnoreQueryFilters: os índices únicos também valem para produtos excluídos logicamente.
        return await DbSet
            .IgnoreQueryFilters()
            .Where(x => ignoreProductId == null || x.Id != ignoreProductId)
            .AnyAsync(x => x.Sku == sku || (barcode != null && barcode != "" && x.Barcode == barcode), cancellationToken);
    }

    public async Task<PagedResult<Product>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(x => x.Category)
            .OrderBy(x => x.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>
        {
            Data = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
