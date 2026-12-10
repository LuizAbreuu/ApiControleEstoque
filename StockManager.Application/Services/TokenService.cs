using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using StockManager.Application.Interfaces;
using StockManager.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace StockManager.Application.Services;

public class TokenService : ITokenService
{
    public const int MinimumSecretLength = 32;

    private readonly IConfiguration _configuration;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>
    /// Lê e valida a chave de assinatura do JWT. Falha cedo se não estiver configurada,
    /// em vez de cair silenciosamente em uma chave fixa no código.
    /// </summary>
    public static byte[] GetSigningKey(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];

        if (string.IsNullOrWhiteSpace(secret) || secret == "USE_ENVIRONMENT_VARIABLES" || secret.Length < MinimumSecretLength)
        {
            throw new InvalidOperationException(
                $"A configuração 'Jwt:Secret' é obrigatória e deve ter pelo menos {MinimumSecretLength} caracteres. " +
                "Defina-a pela variável de ambiente Jwt__Secret (JWT_SECRET no arquivo .env).");
        }

        return Encoding.UTF8.GetBytes(secret);
    }

    public string GenerateAccessToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = GetSigningKey(_configuration);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            }),
            Expires = DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:ExpirationInMinutes"] ?? "60")),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"]
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    public string HashToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash);
    }
}
