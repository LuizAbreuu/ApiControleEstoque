using Microsoft.EntityFrameworkCore;
using StockManager.Application.Interfaces;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Infrastructure.Context;

namespace StockManager.API.Extensions;

public static class SeedDataExtension
{
    private const string DefaultAdminEmail = "admin@stockmanager.com";
    private const string DevelopmentAdminPassword = "Admin@123";

    /// <summary>
    /// Aplica as migrations pendentes e cria os dados iniciais (admin e categoria padrão).
    /// Tenta algumas vezes porque, no Docker, o SQL Server pode ainda estar inicializando.
    /// </summary>
    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeed");
        const int maxAttempts = 10;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await MigrateAndSeedAsync(app, logger);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && IsTransient(ex))
            {
                var delay = TimeSpan.FromSeconds(Math.Min(5 * attempt, 30));
                logger.LogWarning("Banco de dados indisponível (tentativa {Attempt}/{Max}). Nova tentativa em {Delay}s. Erro: {Message}",
                    attempt, maxAttempts, delay.TotalSeconds, ex.Message);
                await Task.Delay(delay);
            }
        }
    }

    private static bool IsTransient(Exception ex) =>
        ex is Microsoft.Data.SqlClient.SqlException or TimeoutException or InvalidOperationException
        || ex.InnerException is Microsoft.Data.SqlClient.SqlException;

    private static async Task MigrateAndSeedAsync(WebApplication app, ILogger logger)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StockManagerDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        // Migrate (e não EnsureCreated) para que o schema evolua junto com as migrations.
        await context.Database.MigrateAsync();

        if (!await context.Users.IgnoreQueryFilters().AnyAsync())
        {
            var adminEmail = configuration["Seed:AdminEmail"] ?? DefaultAdminEmail;
            var adminPassword = configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                if (!app.Environment.IsDevelopment())
                {
                    logger.LogWarning("Seed:AdminPassword não configurado: usuário administrador inicial NÃO foi criado.");
                    return;
                }

                adminPassword = DevelopmentAdminPassword;
                logger.LogWarning("Seed:AdminPassword não configurado. Usando a senha padrão de desenvolvimento para {Email}.", adminEmail);
            }

            await context.Users.AddAsync(new User
            {
                Name = "Administrador do Sistema",
                Email = adminEmail.ToLowerInvariant(),
                PasswordHash = passwordHasher.Hash(adminPassword),
                Role = UserRole.Admin,
                Active = true
            });

            logger.LogInformation("Usuário administrador inicial criado: {Email}", adminEmail);
        }

        if (!await context.Categories.IgnoreQueryFilters().AnyAsync())
        {
            await context.Categories.AddAsync(new Category { Name = "Geral", Active = true });
        }

        await context.SaveChangesAsync();
    }
}
