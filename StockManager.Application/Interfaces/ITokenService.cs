using StockManager.Domain.Entities;

namespace StockManager.Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();

    /// <summary>
    /// Gera o hash (SHA-256) do refresh token. Somente o hash é persistido no banco,
    /// assim um vazamento da tabela não permite reutilizar os tokens.
    /// </summary>
    string HashToken(string token);
}
