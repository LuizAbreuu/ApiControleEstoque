using FluentAssertions;
using Moq;
using StockManager.Application.DTOs.Users;
using StockManager.Application.Interfaces;
using StockManager.Application.UseCases.Users.Commands.CreateUser;
using StockManager.Application.UseCases.Users.Commands.UpdateUser;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Tests.Users;

public class UserHandlersTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly User _admin = new() { Name = "Admin", Email = "admin@x.com", Role = UserRole.Admin };

    public UserHandlersTests()
    {
        _users.Setup(x => x.GetByIdIncludingInactiveAsync(_admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_admin);
        _hasher.Setup(x => x.Hash(It.IsAny<string>())).Returns<string>(p => "hash:" + p);
    }

    [Fact]
    public async Task Admin_nao_pode_desativar_o_proprio_usuario()
    {
        var handler = new UpdateUserCommandHandler(_users.Object, _hasher.Object, _uow.Object);
        var dto = new UpdateUserDto { Name = "Admin", Email = "admin@x.com", Role = "Admin", IsActive = false };

        var result = await handler.Handle(new UpdateUserCommand(_admin.Id, dto, CurrentUserId: _admin.Id), default);

        result.ErrorCode.Should().Be("FORBIDDEN_SELF_CHANGE");
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Atualizacao_sem_senha_mantem_o_hash_atual()
    {
        var outro = new User { Name = "João", Email = "joao@x.com", PasswordHash = "hash-antigo", Role = UserRole.Employee };
        _users.Setup(x => x.GetByIdIncludingInactiveAsync(outro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(outro);
        var handler = new UpdateUserCommandHandler(_users.Object, _hasher.Object, _uow.Object);

        var dto = new UpdateUserDto { Name = "João Silva", Email = "JOAO@x.com", Role = "Employee", IsActive = false };
        var result = await handler.Handle(new UpdateUserCommand(outro.Id, dto, _admin.Id), default);

        result.IsSuccess.Should().BeTrue();
        outro.PasswordHash.Should().Be("hash-antigo");
        outro.Email.Should().Be("joao@x.com");
        outro.Active.Should().BeFalse();
    }

    [Fact]
    public async Task Criacao_com_email_duplicado_retorna_conflito()
    {
        _users.Setup(x => x.ExistsByEmailAsync("dup@x.com", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var handler = new CreateUserCommandHandler(_users.Object, _hasher.Object, _uow.Object);

        var result = await handler.Handle(new CreateUserCommand(
            new CreateUserDto { Name = "Dup", Email = "Dup@x.com", Password = "Senha123", Role = "Employee" }, _admin.Id), default);

        result.ErrorCode.Should().Be("CONFLICT");
    }

    [Fact]
    public async Task Criacao_valida_salva_senha_com_hash()
    {
        User? salvo = null;
        _users.Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => salvo = u);
        var handler = new CreateUserCommandHandler(_users.Object, _hasher.Object, _uow.Object);

        var result = await handler.Handle(new CreateUserCommand(
            new CreateUserDto { Name = "Ana", Email = "ana@x.com", Password = "Senha123", Role = "admin" }, _admin.Id), default);

        result.IsSuccess.Should().BeTrue();
        salvo!.PasswordHash.Should().Be("hash:Senha123");
        salvo.Role.Should().Be(UserRole.Admin);
    }
}
