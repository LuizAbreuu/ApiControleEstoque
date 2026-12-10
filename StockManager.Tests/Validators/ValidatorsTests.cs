using FluentAssertions;
using StockManager.Application.DTOs;
using StockManager.Application.DTOs.Users;
using StockManager.Application.Validators;

namespace StockManager.Tests.Validators;

public class ValidatorsTests
{
    [Theory]
    [InlineData("curta1A")]      // menos de 8 caracteres
    [InlineData("semnumeroA")]   // sem número
    [InlineData("SEMMINUSC1")]   // sem minúscula
    [InlineData("semmaiusc1")]   // sem maiúscula
    public void Senha_fraca_e_rejeitada(string senha)
    {
        var result = new CreateUserDtoValidator().Validate(new CreateUserDto
        {
            Name = "Teste", Email = "t@t.com", Password = senha, Role = "Employee"
        });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Perfil_invalido_e_rejeitado()
    {
        var result = new CreateUserDtoValidator().Validate(new CreateUserDto
        {
            Name = "Teste", Email = "t@t.com", Password = "Senha123", Role = "Root"
        });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Atualizacao_sem_senha_e_valida()
    {
        var result = new UpdateUserDtoValidator().Validate(new UpdateUserDto
        {
            Name = "Teste", Email = "t@t.com", Role = "Admin"
        });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 10, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    [InlineData(1, 100, true)]
    public void Paginacao_respeita_limites(int page, int size, bool valid)
    {
        new PaginationQueryDtoValidator().Validate(new PaginationQueryDto { PageNumber = page, PageSize = size })
            .IsValid.Should().Be(valid);
    }
}
