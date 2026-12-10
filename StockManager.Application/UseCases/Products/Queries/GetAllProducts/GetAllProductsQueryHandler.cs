using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Products;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Domain.Models;

namespace StockManager.Application.UseCases.Products.Queries.GetAllProducts;

public class GetAllProductsQueryHandler : IRequestHandler<GetAllProductsQuery, Result<PagedResult<ProductDto>>>
{
    private readonly IProductRepository _productRepository;
    private readonly IProductBatchRepository _productBatchRepository;

    public GetAllProductsQueryHandler(
        IProductRepository productRepository,
        IProductBatchRepository productBatchRepository)
    {
        _productRepository = productRepository;
        _productBatchRepository = productBatchRepository;
    }

    public async Task<Result<PagedResult<ProductDto>>> Handle(GetAllProductsQuery request, CancellationToken cancellationToken)
    {
        // Paginação feita no banco + estoque calculado em uma única consulta agrupada
        // (antes: todos os produtos em memória e uma consulta de lotes por produto).
        var page = await _productRepository.GetPagedAsync(request.Query.PageNumber, request.Query.PageSize, cancellationToken);
        var products = page.Data.ToList();

        var stockByProduct = await _productBatchRepository.GetStockByProductIdsAsync(
            products.Select(x => x.Id), cancellationToken);

        var result = new PagedResult<ProductDto>
        {
            Data = products
                .Select(p => ProductMapper.ToDto(p, p.Category?.Name ?? string.Empty, stockByProduct.GetValueOrDefault(p.Id)))
                .ToList(),
            TotalCount = page.TotalCount,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        };

        return Result<PagedResult<ProductDto>>.Success(result);
    }
}
