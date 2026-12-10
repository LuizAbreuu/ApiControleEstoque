using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Users;
using StockManager.Domain.Interfaces.Repositories;
using StockManager.Domain.Models;

namespace StockManager.Application.UseCases.Users.Queries.GetUsers;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, Result<PagedResult<UserListItemDto>>>
{
    private readonly IUserRepository _userRepository;

    public GetUsersQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<PagedResult<UserListItemDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var page = await _userRepository.GetPagedAsync(request.Query.PageNumber, request.Query.PageSize, cancellationToken);

        return Result<PagedResult<UserListItemDto>>.Success(new PagedResult<UserListItemDto>
        {
            Data = page.Data.Select(UserMapper.ToDto).ToList(),
            TotalCount = page.TotalCount,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        });
    }
}
