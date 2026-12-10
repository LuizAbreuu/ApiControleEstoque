using MediatR;
using StockManager.Application.Common;

namespace StockManager.Application.UseCases.Products.Commands.DeleteProduct;

public record DeleteProductCommand(Guid Id, Guid UserId) : IRequest<Result>;
