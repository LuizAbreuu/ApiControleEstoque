using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StockManager.IntegrationTests.Infrastructure;

namespace StockManager.IntegrationTests;

public class DatabaseTests : ApiTestBase
{
    public DatabaseTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Todas_as_migrations_foram_aplicadas_e_o_modelo_bate_com_o_snapshot()
    {
        await using var scope = Factory.CreateDbScope(out var context);

        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        context.Database.HasPendingModelChanges().Should().BeFalse(
            "toda mudança no modelo precisa vir acompanhada de uma migration");
    }

    [Fact]
    public async Task Health_check_responde_200()
    {
        var response = await Factory.CreateClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
