using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Stock;
using StockManager.Domain.Models;

namespace StockManager.Application.UseCases.Stock.Queries.GetStockMovements;

public record GetStockMovementsQuery(PaginationQueryDto Query, Guid? ProductId) : IRequest<Result<PagedResult<StockMovementDto>>>;
