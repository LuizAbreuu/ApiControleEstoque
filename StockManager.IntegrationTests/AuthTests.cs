using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using StockManager.Application.DTOs.Auth;
using StockManager.Application.DTOs.Users;
using StockManager.IntegrationTests.Infrastructure;

namespace StockManager.IntegrationTests;

public class AuthTests : ApiTestBase
{
    public AuthTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Login_do_admin_criado_pelo_seed_retorna_tokens()
    {
        var auth = await LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        auth.AccessToken.Should().NotBeNullOrWhiteSpace();
        auth.RefreshToken.Should().NotBeNullOrWhiteSpace();
        auth.User.Email.Should().Be(ApiFactory.AdminEmail);
    }

    [Fact]
    public async Task Login_com_senha_errada_retorna_401()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto { Email = ApiFactory.AdminEmail, Password = "SenhaErrada1" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Endpoint_protegido_sem_token_retorna_401()
    {
        var response = await Factory.CreateClient().GetAsync("/api/products");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_token_e_rotacionado_e_o_antigo_nao_pode_ser_reutilizado()
    {
        var client = Factory.CreateClient();
        var login = await LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var first = await client.PostAsJsonAsync("/api/auth/refresh-token", new RefreshTokenRequestDto { RefreshToken = login.RefreshToken });
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var renewed = (await first.Content.ReadFromJsonAsync<AuthResponseDto>(Json))!;
        renewed.RefreshToken.Should().NotBe(login.RefreshToken);

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh-token", new RefreshTokenRequestDto { RefreshToken = login.RefreshToken });
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Funcionario_nao_pode_criar_produto_e_usuario_desativado_nao_faz_login()
    {
        var admin = await CreateAuthenticatedClientAsync();
        var email = $"{Guid.NewGuid():N}@teste.com";
        const string password = "Funcionario1";

        var create = await admin.PostAsJsonAsync("/api/users", new CreateUserDto
        {
            Name = "Funcionário de teste",
            Email = email,
            Password = password,
            Role = "Employee"
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var userId = created.RootElement.GetProperty("id").GetGuid();

        // Funcionário autenticado, mas sem permissão de Admin.
        var employee = await CreateAuthenticatedClientAsync(email, password);
        var forbidden = await employee.PostAsJsonAsync("/api/products", new { });
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Desativa e confirma que o login passa a ser recusado.
        var deactivate = await admin.PutAsJsonAsync($"/api/users/{userId}", new UpdateUserDto
        {
            Name = "Funcionário de teste",
            Email = email,
            Role = "Employee",
            IsActive = false
        });
        deactivate.StatusCode.Should().Be(HttpStatusCode.OK, await deactivate.Content.ReadAsStringAsync());

        var login = await Factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequestDto { Email = email, Password = password });
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
