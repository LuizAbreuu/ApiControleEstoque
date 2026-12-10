using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Products;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, Result<ProductDto>>
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IProductBatchRepository _productBatchRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IProductBatchRepository productBatchRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _productBatchRepository = productBatchRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProductDto>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product == null || !product.Active)
            return Result<ProductDto>.Failure("Produto não encontrado.", "NOT_FOUND");

        var category = await _categoryRepository.GetByIdAsync(request.Dto.CategoryId, cancellationToken);
        if (category == null || !category.Active)
            return Result<ProductDto>.Failure("Categoria não encontrada.", "NOT_FOUND");

        var sku = request.Dto.Sku.Trim();
        var barcode = request.Dto.Barcode?.Trim() ?? string.Empty;

        if (await _productRepository.ExistsBySkuOrBarcodeAsync(sku, barcode, request.Id, cancellationToken))
            return Result<ProductDto>.Failure("Já existe outro produto com o mesmo SKU ou Código de Barras.", "CONFLICT");

        product.Name = request.Dto.Name.Trim();
        product.Description = request.Dto.Description?.Trim() ?? string.Empty;
        product.Price = request.Dto.Price;
        product.Sku = sku;
        product.Barcode = barcode;
        product.MinimumStock = request.Dto.MinimumStock;
        product.UnitMeasure = (UnitMeasure)request.Dto.UnitMeasure;
        product.CategoryId = request.Dto.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;
        product.UpdatedBy = request.UserId;

        _productRepository.Update(product);
        await _unitOfWork.CommitAsync(cancellationToken);

        var stock = await _productBatchRepository.GetStockByProductIdsAsync(new[] { product.Id }, cancellationToken);

        return Result<ProductDto>.Success(
            ProductMapper.ToDto(product, category.Name, stock.GetValueOrDefault(product.Id)));
    }
}
