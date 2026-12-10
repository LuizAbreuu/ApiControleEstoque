using FluentAssertions;
using Microsoft.Extensions.Configuration;
using StockManager.Application.Services;

namespace StockManager.Tests.Auth;

public class TokenServiceTests
{
    private static IConfiguration Config(string? secret) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Secret"] = secret })
        .Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("curta")]
    [InlineData("USE_ENVIRONMENT_VARIABLES")]
    public void GetSigningKey_falha_sem_segredo_valido(string? secret)
    {
        var act = () => TokenService.GetSigningKey(Config(secret));

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void HashToken_e_deterministico_e_diferente_do_valor_original()
    {
        var service = new TokenService(Config(new string('k', 40)));

        var hash = service.HashToken("abc");

        hash.Should().Be(service.HashToken("abc"));
        hash.Should().NotBe("abc");
        hash.Should().HaveLength(64);
    }
}
