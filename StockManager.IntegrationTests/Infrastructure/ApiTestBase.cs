using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using StockManager.Application.DTOs.Auth;
using StockManager.Application.DTOs.Categories;
using StockManager.Application.DTOs.Products;
using StockManager.Application.DTOs.Stock;
using StockManager.Domain.Enums;

namespace StockManager.IntegrationTests.Infrastructure;

/// <summary>
/// Helpers comuns. Cada teste cria seus próprios dados com SKUs/e-mails únicos,
/// então os testes não dependem de ordem nem de limpeza do banco.
/// </summary>
[Collection(ApiCollection.Name)]
public abstract class ApiTestBase
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected ApiTestBase(ApiFactory factory)
    {
        Factory = factory;
    }

    protected ApiFactory Factory { get; }

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 13, 50)];

    protected async Task<AuthResponseDto> LoginAsync(string email, string password)
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequestDto { Email = email, Password = password });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AuthResponseDto>(Json))!;
    }

    protected async Task<HttpClient> CreateAuthenticatedClientAsync(string email = ApiFactory.AdminEmail, string password = ApiFactory.AdminPassword)
    {
        var auth = await LoginAsync(email, password);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    protected static async Task<Guid> GetDefaultCategoryIdAsync(HttpClient client)
    {
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Json);
        categories.Should().NotBeNullOrEmpty("o seed cria a categoria padrão");
        return categories![0].Id;
    }

    protected static async Task<ProductDto> CreateProductAsync(HttpClient client, string? sku = null, string barcode = "")
    {
        var request = new CreateProductDto
        {
            Name = "Produto de teste",
            Description = "Criado pelos testes de integração",
            Price = 10.5m,
            Sku = sku ?? Unique("SKU"),
            Barcode = barcode,
            MinimumStock = 1,
            UnitMeasure = (int)UnitMeasure.UN,
            CategoryId = await GetDefaultCategoryIdAsync(client)
        };

        var response = await client.PostAsJsonAsync("/api/products", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ProductDto>(Json))!;
    }

    protected static async Task StockEntryAsync(HttpClient client, Guid productId, string batch, int quantity, DateTime expiration)
    {
        var response = await client.PostAsJsonAsync("/api/stock/entry", new StockEntryDto
        {
            ProductId = productId,
            BatchNumber = batch,
            Quantity = quantity,
            ExpirationDate = expiration
        });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    protected static async Task<int> GetCurrentStockAsync(HttpClient client, Guid productId)
    {
        var product = await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}", Json);
        return product!.CurrentStock;
    }

    protected static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
