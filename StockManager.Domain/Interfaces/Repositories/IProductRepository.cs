using StockManager.Domain.Entities;
using StockManager.Domain.Models;

namespace StockManager.Domain.Interfaces.Repositories;

public interface IProductRepository : IBaseRepository<Product>
{
    /// <summary>
    /// Verifica se já existe produto (inclusive excluído logicamente) com o mesmo SKU ou código de barras.
    /// </summary>
    Task<bool> ExistsBySkuOrBarcodeAsync(string sku, string barcode, Guid? ignoreProductId = null, CancellationToken cancellationToken = default);

    Task<PagedResult<Product>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
