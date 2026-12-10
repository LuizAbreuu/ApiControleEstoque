namespace StockManager.Application.DTOs.Users;

public class UpdateUserDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    /// <summary>Opcional: quando informado, redefine a senha do usuário.</summary>
    public string? Password { get; set; }
    public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
}
