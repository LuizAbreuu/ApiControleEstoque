using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Exceptions;
using StockManager.Infrastructure.Repositories;
using StockManager.IntegrationTests.Infrastructure;

namespace StockManager.IntegrationTests;

public class ProductTests : ApiTestBase
{
    public ProductTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Varios_produtos_sem_codigo_de_barras_podem_coexistir()
    {
        // Valida o índice único filtrado de Barcode no SQL Server real.
        var client = await CreateAuthenticatedClientAsync();

        var first = await CreateProductAsync(client, barcode: "");
        var second = await CreateProductAsync(client, barcode: "");

        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task Sku_duplicado_retorna_409()
    {
        var client = await CreateAuthenticatedClientAsync();
        var existing = await CreateProductAsync(client);

        var response = await client.PostAsJsonAsync("/api/products", new
        {
            Name = "Duplicado",
            Price = 1m,
            Sku = existing.Sku,
            UnitMeasure = (int)UnitMeasure.UN,
            CategoryId = existing.CategoryId
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Indice_unico_do_banco_vira_ConflictException_quando_a_checagem_da_aplicacao_e_contornada()
    {
        // Simula a corrida em que duas requisições passam pela checagem de SKU ao mesmo tempo:
        // quem barra a segunda é o índice único do banco, e o UnitOfWork traduz para 409.
        var client = await CreateAuthenticatedClientAsync();
        var existing = await CreateProductAsync(client);

        await using var scope = Factory.CreateDbScope(out var context);
        context.Products.Add(new Product
        {
            Name = "Duplicado direto no banco",
            Sku = existing.Sku,
            Price = 1m,
            UnitMeasure = UnitMeasure.UN,
            CategoryId = existing.CategoryId
        });

        var act = () => new UnitOfWork(context).CommitAsync();

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Produto_com_estoque_nao_pode_ser_excluido_e_sem_estoque_pode()
    {
        var client = await CreateAuthenticatedClientAsync();
        var withStock = await CreateProductAsync(client);
        await StockEntryAsync(client, withStock.Id, "L1", 5, DateTime.UtcNow.AddMonths(6));

        var blocked = await client.DeleteAsync($"/api/products/{withStock.Id}");
        blocked.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorCodeAsync(blocked)).Should().Be("PRODUCT_HAS_STOCK");

        var empty = await CreateProductAsync(client);
        var deleted = await client.DeleteAsync($"/api/products/{empty.Id}");
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await client.GetAsync($"/api/products/{empty.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Exclusão é lógica: o registro continua no banco, apenas fora dos filtros globais.
        await using var scope = Factory.CreateDbScope(out var context);
        var row = await context.Products.IgnoreQueryFilters().SingleAsync(p => p.Id == empty.Id);
        row.Should().NotBeNull();
    }
}
