using StockManager.Domain.Entities;

namespace StockManager.Application.DTOs.Users;

public static class UserMapper
{
    public static UserListItemDto ToDto(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role.ToString(),
        IsActive = user.Active,
        CreatedAt = user.CreatedAt
    };
}
