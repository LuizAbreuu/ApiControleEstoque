using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit.Abstractions;
using Microsoft.EntityFrameworkCore;
using StockManager.Application.DTOs.Stock;
using StockManager.Domain.Enums;
using StockManager.Domain.Exceptions;
using StockManager.Domain.Models;
using StockManager.Infrastructure.Repositories;
using StockManager.IntegrationTests.Infrastructure;

namespace StockManager.IntegrationTests;

public class StockTests : ApiTestBase
{
    private readonly ITestOutputHelper _output;

    public StockTests(ApiFactory factory, ITestOutputHelper output) : base(factory)
    {
        _output = output;
    }

    [Fact]
    public async Task Saida_consome_lotes_por_FEFO_e_registra_o_historico()
    {
        var client = await CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client);

        // Lote que vence depois é cadastrado primeiro, para provar que a ordem é por validade.
        await StockEntryAsync(client, product.Id, "VENCE-DEPOIS", 10, DateTime.UtcNow.AddMonths(12));
        await StockEntryAsync(client, product.Id, "VENCE-ANTES", 5, DateTime.UtcNow.AddMonths(1));

        var output = await client.PostAsJsonAsync("/api/stock/output", new StockOutputDto { ProductId = product.Id, Quantity = 7 });
        output.StatusCode.Should().Be(HttpStatusCode.OK, await output.Content.ReadAsStringAsync());

        (await GetCurrentStockAsync(client, product.Id)).Should().Be(8);

        var history = await client.GetFromJsonAsync<PagedResult<StockMovementDto>>(
            $"/api/stock/movements?productId={product.Id}&pageSize=50", Json);
        var outputs = history!.Data.Where(m => m.Type == "OUTPUT").ToList();

        outputs.Should().HaveCount(2);
        outputs.Single(m => m.BatchNumber == "VENCE-ANTES").Quantity.Should().Be(5);
        outputs.Single(m => m.BatchNumber == "VENCE-DEPOIS").Quantity.Should().Be(2);
        history.Data.Should().OnlyContain(m => m.UserName != "");
    }

    [Fact]
    public async Task Saida_maior_que_o_estoque_e_recusada_sem_alterar_nada()
    {
        var client = await CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client);
        await StockEntryAsync(client, product.Id, "L1", 3, DateTime.UtcNow.AddMonths(3));

        var response = await client.PostAsJsonAsync("/api/stock/output", new StockOutputDto { ProductId = product.Id, Quantity = 4 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetCurrentStockAsync(client, product.Id)).Should().Be(3);
    }

    [Fact]
    public async Task Entrada_em_lote_existente_com_validade_diferente_e_recusada()
    {
        var client = await CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client);
        await StockEntryAsync(client, product.Id, "L1", 3, DateTime.UtcNow.Date.AddMonths(3));

        var response = await client.PostAsJsonAsync("/api/stock/entry", new StockEntryDto
        {
            ProductId = product.Id,
            BatchNumber = "L1",
            Quantity = 2,
            ExpirationDate = DateTime.UtcNow.Date.AddMonths(5)
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorCodeAsync(response)).Should().Be("BATCH_EXPIRATION_MISMATCH");
    }

    [Fact]
    public async Task RowVersion_impede_que_duas_atualizacoes_simultaneas_do_mesmo_lote_se_sobrescrevam()
    {
        // Cenário determinístico do conflito: dois contextos leem o mesmo lote,
        // o primeiro grava, o segundo tenta gravar com a versão antiga.
        var client = await CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client);
        await StockEntryAsync(client, product.Id, "L1", 10, DateTime.UtcNow.AddMonths(3));

        await using var scopeA = Factory.CreateDbScope(out var contextA);
        await using var scopeB = Factory.CreateDbScope(out var contextB);

        var batchA = await contextA.ProductBatches.SingleAsync(b => b.ProductId == product.Id);
        var batchB = await contextB.ProductBatches.SingleAsync(b => b.ProductId == product.Id);

        batchA.Quantity -= 6;
        await new UnitOfWork(contextA).CommitAsync();

        batchB.Quantity -= 6;
        var secondWrite = () => new UnitOfWork(contextB).CommitAsync();

        await secondWrite.Should().ThrowAsync<ConflictException>();
        (await GetCurrentStockAsync(client, product.Id)).Should().Be(4);
    }

    [Fact]
    public async Task Saidas_em_paralelo_nunca_deixam_o_estoque_negativo()
    {
        const int initialStock = 10;
        const int parallelRequests = 20;

        var client = await CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client);
        await StockEntryAsync(client, product.Id, "L1", initialStock, DateTime.UtcNow.AddMonths(3));

        var responses = await Task.WhenAll(Enumerable.Range(0, parallelRequests).Select(_ =>
            client.PostAsJsonAsync("/api/stock/output", new StockOutputDto { ProductId = product.Id, Quantity = 1 })));

        var statuses = responses.Select(r => r.StatusCode).ToList();
        statuses.Should().OnlyContain(s => s == HttpStatusCode.OK || s == HttpStatusCode.Conflict || s == HttpStatusCode.BadRequest,
            "cada saída ou é aplicada, ou perde a corrida (409), ou encontra estoque insuficiente (400)");

        _output.WriteLine(string.Join(", ", statuses.GroupBy(s => s).Select(g => $"{(int)g.Key}: {g.Count()}")));

        var succeeded = statuses.Count(s => s == HttpStatusCode.OK);
        succeeded.Should().BeLessThanOrEqualTo(initialStock);

        // Invariante principal: o estoque final bate exatamente com as saídas aceitas.
        (await GetCurrentStockAsync(client, product.Id)).Should().Be(initialStock - succeeded);

        await using var scope = Factory.CreateDbScope(out var context);
        var outputMovements = await context.StockMovements.CountAsync(m =>
            m.Type == MovementType.Output && m.ProductBatch!.ProductId == product.Id);
        outputMovements.Should().Be(succeeded);
    }
}
