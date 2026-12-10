using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Users;

namespace StockManager.Application.UseCases.Users.Commands.UpdateUser;

public record UpdateUserCommand(Guid Id, UpdateUserDto Dto, Guid CurrentUserId) : IRequest<Result<UserListItemDto>>;
