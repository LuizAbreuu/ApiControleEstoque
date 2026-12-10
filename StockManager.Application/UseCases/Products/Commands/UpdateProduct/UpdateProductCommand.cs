using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Products;

namespace StockManager.Application.UseCases.Products.Commands.UpdateProduct;

public record UpdateProductCommand(Guid Id, UpdateProductDto Dto, Guid UserId) : IRequest<Result<ProductDto>>;
