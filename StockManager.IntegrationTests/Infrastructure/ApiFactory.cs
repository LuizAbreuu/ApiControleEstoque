using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StockManager.Infrastructure.Context;
using Testcontainers.MsSql;

namespace StockManager.IntegrationTests.Infrastructure;

/// <summary>
/// Sobe a API completa (pipeline HTTP, autenticação, MediatR, EF Core) contra um
/// SQL Server real em container. O container é criado uma única vez por execução
/// e compartilhado por todas as classes de teste da coleção <see cref="ApiCollection"/>.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@stockmanager.com";
    public const string AdminPassword = "Admin@Test123";

    private const string JwtSecret = "integration-tests-secret-key-with-at-least-32-chars";

    // Mesma imagem usada no docker-compose.
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();

        // Força a criação do host: aplica migrations e o seed do admin antes do primeiro teste.
        _ = Server;
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection", _sqlServer.GetConnectionString());
        builder.UseSetting("Jwt:Secret", JwtSecret);
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
    }

    /// <summary>Novo DbContext (escopo próprio) para preparar ou inspecionar dados direto no banco.</summary>
    public AsyncServiceScope CreateDbScope(out StockManagerDbContext context)
    {
        var scope = Services.CreateAsyncScope();
        context = scope.ServiceProvider.GetRequiredService<StockManagerDbContext>();
        return scope;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API + SQL Server";
}
