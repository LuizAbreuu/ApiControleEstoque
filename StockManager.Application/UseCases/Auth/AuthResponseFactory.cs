using Microsoft.Extensions.Configuration;
using StockManager.Application.DTOs.Auth;
using StockManager.Application.Interfaces;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Auth;

/// <summary>
/// Centraliza a emissão de access token + refresh token, usada pelo login e pelo refresh.
/// </summary>
public static class AuthResponseFactory
{
    public static async Task<AuthResponseDto> IssueTokensAsync(
        User user,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var accessToken = tokenService.GenerateAccessToken(user);
        var refreshTokenValue = tokenService.GenerateRefreshToken();
        var expiresInMinutes = int.Parse(configuration["Jwt:ExpirationInMinutes"] ?? "60");
        var refreshTokenExpirationDays = int.Parse(configuration["Jwt:RefreshTokenExpirationInDays"] ?? "7");

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            Token = tokenService.HashToken(refreshTokenValue),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshTokenExpirationDays)
        }, cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            ExpiresIn = expiresInMinutes * 60,
            User = new UserDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString()
            }
        };
    }
}
