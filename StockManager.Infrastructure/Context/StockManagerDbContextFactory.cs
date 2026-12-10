using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StockManager.Infrastructure.Context;

/// <summary>
/// Usada apenas pelas ferramentas do EF (dotnet ef migrations add / database update),
/// para não depender de subir a API (e de seus segredos) só para gerar migrations.
/// A connection string pode ser passada pela variável de ambiente ConnectionStrings__DefaultConnection.
/// </summary>
public class StockManagerDbContextFactory : IDesignTimeDbContextFactory<StockManagerDbContext>
{
    public StockManagerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=StockManagerDb;User Id=sa;Password=placeholder;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<StockManagerDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new StockManagerDbContext(options);
    }
}
