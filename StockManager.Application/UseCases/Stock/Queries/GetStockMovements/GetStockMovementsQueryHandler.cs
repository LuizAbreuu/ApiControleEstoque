using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Stock;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Domain.Models;

namespace StockManager.Application.UseCases.Stock.Queries.GetStockMovements;

public class GetStockMovementsQueryHandler : IRequestHandler<GetStockMovementsQuery, Result<PagedResult<StockMovementDto>>>
{
    private readonly IStockMovementRepository _stockMovementRepository;

    public GetStockMovementsQueryHandler(IStockMovementRepository stockMovementRepository)
    {
        _stockMovementRepository = stockMovementRepository;
    }

    public async Task<Result<PagedResult<StockMovementDto>>> Handle(GetStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var page = await _stockMovementRepository.GetPagedHistoryAsync(
            request.Query.PageNumber, request.Query.PageSize, request.ProductId, cancellationToken);

        var result = new PagedResult<StockMovementDto>
        {
            Data = page.Data.Select(x => new StockMovementDto
            {
                Id = x.Id,
                Type = ToApiType(x.Type),
                ProductId = x.ProductId,
                ProductName = x.ProductName,
                Sku = x.Sku,
                BatchNumber = x.BatchNumber,
                Quantity = x.Quantity,
                Date = DateTime.SpecifyKind(x.Date, DateTimeKind.Utc),
                Observation = x.Observation,
                UserName = x.UserName
            }).ToList(),
            TotalCount = page.TotalCount,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        };

        return Result<PagedResult<StockMovementDto>>.Success(result);
    }

    private static string ToApiType(MovementType type) => type switch
    {
        MovementType.Entry => "ENTRY",
        MovementType.Output => "OUTPUT",
        MovementType.Adjustment => "ADJUSTMENT",
        MovementType.Disposal => "DISPOSAL",
        _ => type.ToString().ToUpperInvariant()
    };
}
