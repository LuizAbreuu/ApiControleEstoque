namespace StockManager.Application.DTOs.Users;

public class CreateUserDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    /// <summary>"Admin" ou "Employee".</summary>
    public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
}
