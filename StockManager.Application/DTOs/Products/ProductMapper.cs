using StockManager.Domain.Entities;

namespace StockManager.Application.DTOs.Products;

public static class ProductMapper
{
    public static ProductDto ToDto(Product product, string categoryName, int currentStock) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Sku = product.Sku,
        Barcode = product.Barcode,
        MinimumStock = product.MinimumStock,
        UnitMeasure = product.UnitMeasure.ToString(),
        CategoryId = product.CategoryId,
        CategoryName = categoryName,
        CurrentStock = currentStock
    };
}
