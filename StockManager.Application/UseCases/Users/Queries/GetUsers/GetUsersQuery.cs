using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Users;
using StockManager.Domain.Models;

namespace StockManager.Application.UseCases.Users.Queries.GetUsers;

public record GetUsersQuery(PaginationQueryDto Query) : IRequest<Result<PagedResult<UserListItemDto>>>;
