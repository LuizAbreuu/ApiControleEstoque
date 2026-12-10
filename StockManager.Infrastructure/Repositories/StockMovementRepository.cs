using Microsoft.EntityFrameworkCore;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Domain.Models;
using StockManager.Infrastructure.Context;

namespace StockManager.Infrastructure.Repositories;

public class StockMovementRepository : BaseRepository<StockMovement>, IStockMovementRepository
{
    public StockMovementRepository(StockManagerDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<PagedResult<StockMovementView>> GetPagedHistoryAsync(int pageNumber, int pageSize, Guid? productId = null, CancellationToken cancellationToken = default)
    {
        // O histórico é um registro de auditoria: mostra movimentações mesmo de produtos/usuários
        // excluídos logicamente, por isso ignora os filtros globais nas navegações.
        var query = DbSet
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(x => x.Active);

        if (productId.HasValue)
            query = query.Where(x => x.ProductBatch!.ProductId == productId.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new StockMovementView
            {
                Id = x.Id,
                Type = x.Type,
                Quantity = x.Quantity,
                Date = x.CreatedAt,
                Observation = x.Observation,
                ProductId = x.ProductBatch!.ProductId,
                ProductName = x.ProductBatch.Product!.Name,
                Sku = x.ProductBatch.Product.Sku,
                BatchNumber = x.ProductBatch.BatchNumber,
                UserName = x.User!.Name
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<StockMovementView>
        {
            Data = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
