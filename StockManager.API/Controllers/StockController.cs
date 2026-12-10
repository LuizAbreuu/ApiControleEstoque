using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Stock;
using StockManager.Application.UseCases.Stock.Commands.StockEntry;
using StockManager.Application.UseCases.Stock.Commands.StockOutput;
using StockManager.Application.UseCases.Stock.Queries.GetStockMovements;

namespace StockManager.API.Controllers;

[Route("api/[controller]")]
[Authorize]
public class StockController : ApiControllerBase
{
    private readonly IMediator _mediator;

    public StockController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("entry")]
    public async Task<IActionResult> Entry([FromBody] StockEntryDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new StockEntryCommand(request, CurrentUserId), cancellationToken);
        return result.IsSuccess ? Ok(new { Message = "Entrada registrada com sucesso." }) : Failure(result);
    }

    [HttpPost("output")]
    public async Task<IActionResult> Output([FromBody] StockOutputDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new StockOutputCommand(request, CurrentUserId), cancellationToken);
        return result.IsSuccess ? Ok(new { Message = "Saída registrada com sucesso." }) : Failure(result);
    }

    /// <summary>
    /// Histórico de movimentações (mais recentes primeiro), opcionalmente filtrado por produto.
    /// </summary>
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements([FromQuery] PaginationQueryDto query, [FromQuery] Guid? productId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetStockMovementsQuery(query, productId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }
}
