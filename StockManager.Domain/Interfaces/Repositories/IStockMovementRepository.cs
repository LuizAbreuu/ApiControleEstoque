using StockManager.Domain.Entities;
using StockManager.Domain.Models;

namespace StockManager.Domain.Interfaces.Repositories;

public interface IStockMovementRepository : IBaseRepository<StockMovement>
{
    Task<PagedResult<StockMovementView>> GetPagedHistoryAsync(int pageNumber, int pageSize, Guid? productId = null, CancellationToken cancellationToken = default);
}
