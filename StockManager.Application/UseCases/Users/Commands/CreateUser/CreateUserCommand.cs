using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Users;

namespace StockManager.Application.UseCases.Users.Commands.CreateUser;

public record CreateUserCommand(CreateUserDto Dto, Guid CurrentUserId) : IRequest<Result<UserListItemDto>>;
