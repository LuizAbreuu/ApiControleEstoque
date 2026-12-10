using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Users;
using StockManager.Application.UseCases.Users.Commands.CreateUser;
using StockManager.Application.UseCases.Users.Commands.UpdateUser;
using StockManager.Application.UseCases.Users.Queries.GetUsers;

namespace StockManager.API.Controllers;

[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ApiControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUsersQuery(query), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateUserCommand(request, CurrentUserId), cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Failure(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateUserCommand(id, request, CurrentUserId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }
}
