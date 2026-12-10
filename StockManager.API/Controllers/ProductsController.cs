using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Products;
using StockManager.Application.UseCases.Products.Commands.CreateProduct;
using StockManager.Application.UseCases.Products.Commands.DeleteProduct;
using StockManager.Application.UseCases.Products.Commands.UpdateProduct;
using StockManager.Application.UseCases.Products.Queries.GetAllProducts;
using StockManager.Application.UseCases.Products.Queries.GetProductById;

namespace StockManager.API.Controllers;

[Route("api/[controller]")]
[Authorize]
public class ProductsController : ApiControllerBase
{
    private readonly IMediator _mediator;

    public ProductsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetAllProductsQuery(query), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateProductDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateProductCommand(request), cancellationToken);
        if (!result.IsSuccess)
            return Failure(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateProductCommand(id, request, CurrentUserId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteProductCommand(id, CurrentUserId), cancellationToken);
        return result.IsSuccess ? NoContent() : Failure(result);
    }
}
