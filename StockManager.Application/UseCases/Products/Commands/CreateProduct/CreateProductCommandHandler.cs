using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Products;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Products.Commands.CreateProduct;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Result<ProductDto>>
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProductDto>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var category = await _categoryRepository.GetByIdAsync(request.Dto.CategoryId, cancellationToken);
        if (category == null || !category.Active)
            return Result<ProductDto>.Failure("Categoria não encontrada.", "NOT_FOUND");

        var sku = request.Dto.Sku.Trim();
        var barcode = request.Dto.Barcode?.Trim() ?? string.Empty;

        if (await _productRepository.ExistsBySkuOrBarcodeAsync(sku, barcode, null, cancellationToken))
            return Result<ProductDto>.Failure("Já existe um produto com o mesmo SKU ou Código de Barras.", "CONFLICT");

        var product = new Product
        {
            Name = request.Dto.Name.Trim(),
            Description = request.Dto.Description?.Trim() ?? string.Empty,
            Price = request.Dto.Price,
            Sku = sku,
            Barcode = barcode,
            MinimumStock = request.Dto.MinimumStock,
            UnitMeasure = (UnitMeasure)request.Dto.UnitMeasure,
            CategoryId = request.Dto.CategoryId
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<ProductDto>.Success(ProductMapper.ToDto(product, category.Name, currentStock: 0));
    }
}
