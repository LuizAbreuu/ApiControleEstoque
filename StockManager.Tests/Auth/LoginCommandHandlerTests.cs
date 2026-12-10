using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using StockManager.Application.Interfaces;
using StockManager.Application.Services;
using StockManager.Application.UseCases.Auth.Commands.Login;
using StockManager.Application.UseCases.Auth.Commands.RefreshToken;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;
using RefreshTokenEntity = StockManager.Domain.Entities.RefreshToken;

namespace StockManager.Tests.Auth;

public class AuthHandlersTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly IConfiguration _configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = new string('x', 48),
            ["Jwt:Issuer"] = "StockManagerAPI",
            ["Jwt:Audience"] = "StockManagerClient"
        })
        .Build();

    private readonly TokenService _tokenService;
    private readonly User _user = new() { Name = "Maria", Email = "maria@teste.com", PasswordHash = "hash", Role = UserRole.Employee };

    public AuthHandlersTests()
    {
        _tokenService = new TokenService(_configuration);
        _users.Setup(x => x.GetByEmailAsync(_user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
    }

    private LoginCommandHandler CreateLogin() =>
        new(_users.Object, _refreshTokens.Object, _uow.Object, _hasher.Object, _tokenService, _configuration);

    [Fact]
    public async Task Login_com_senha_errada_falha()
    {
        _hasher.Setup(x => x.Verify("errada", "hash")).Returns(false);

        var result = await CreateLogin().Handle(new LoginCommand(_user.Email, "errada"), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("UNAUTHORIZED");
    }

    [Fact]
    public async Task Login_de_usuario_inativo_falha_mesmo_com_senha_correta()
    {
        _user.Active = false;
        _hasher.Setup(x => x.Verify("certa", "hash")).Returns(true);

        var result = await CreateLogin().Handle(new LoginCommand(_user.Email, "certa"), default);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Login_valido_persiste_apenas_o_hash_do_refresh_token()
    {
        _hasher.Setup(x => x.Verify("certa", "hash")).Returns(true);
        RefreshTokenEntity? salvo = null;
        _refreshTokens.Setup(x => x.AddAsync(It.IsAny<RefreshTokenEntity>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshTokenEntity, CancellationToken>((t, _) => salvo = t);

        var result = await CreateLogin().Handle(new LoginCommand(_user.Email, "certa"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.AccessToken.Should().NotBeNullOrEmpty();
        salvo.Should().NotBeNull();
        salvo!.Token.Should().NotBe(result.Value.RefreshToken);
        salvo.Token.Should().Be(_tokenService.HashToken(result.Value.RefreshToken));
    }

    [Fact]
    public async Task Refresh_token_busca_pelo_hash_e_rotaciona_o_token()
    {
        const string tokenCliente = "token-do-cliente";
        var armazenado = new RefreshTokenEntity
        {
            Token = _tokenService.HashToken(tokenCliente),
            UserId = _user.Id,
            User = _user,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };
        _refreshTokens.Setup(x => x.GetByTokenAsync(armazenado.Token, It.IsAny<CancellationToken>())).ReturnsAsync(armazenado);

        var handler = new RefreshTokenCommandHandler(_refreshTokens.Object, _uow.Object, _tokenService, _configuration);
        var result = await handler.Handle(new RefreshTokenCommand(tokenCliente), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.RefreshToken.Should().NotBe(tokenCliente);
        _refreshTokens.Verify(x => x.Delete(armazenado), Times.Once);
    }

    [Fact]
    public async Task Refresh_token_expirado_falha()
    {
        var armazenado = new RefreshTokenEntity
        {
            Token = _tokenService.HashToken("velho"),
            User = _user,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        _refreshTokens.Setup(x => x.GetByTokenAsync(armazenado.Token, It.IsAny<CancellationToken>())).ReturnsAsync(armazenado);

        var handler = new RefreshTokenCommandHandler(_refreshTokens.Object, _uow.Object, _tokenService, _configuration);
        var result = await handler.Handle(new RefreshTokenCommand("velho"), default);

        result.ErrorCode.Should().Be("UNAUTHORIZED");
    }
}
