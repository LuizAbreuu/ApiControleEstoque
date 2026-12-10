using MediatR;
using Microsoft.Extensions.Configuration;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Auth;
using StockManager.Application.Interfaces;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Auth.Commands.RefreshToken;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResponseDto>>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IConfiguration configuration)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _configuration = configuration;
    }

    public async Task<Result<AuthResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Result<AuthResponseDto>.Failure("Refresh Token inválido ou expirado.", "UNAUTHORIZED");

        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(tokenHash, cancellationToken);

        if (refreshToken == null || refreshToken.IsExpired)
        {
            return Result<AuthResponseDto>.Failure("Refresh Token inválido ou expirado.", "UNAUTHORIZED");
        }

        var user = refreshToken.User;
        if (user == null || !user.Active)
        {
            return Result<AuthResponseDto>.Failure("Usuário inválido ou inativo.", "UNAUTHORIZED");
        }

        // Rotação: o token usado é revogado e um novo é emitido.
        _refreshTokenRepository.Delete(refreshToken);

        var response = await AuthResponseFactory.IssueTokensAsync(
            user, _tokenService, _refreshTokenRepository, _configuration, cancellationToken);

        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<AuthResponseDto>.Success(response);
    }
}
