using FluentAssertions;
using Moq;
using StockManager.Application.DTOs.Stock;
using StockManager.Application.UseCases.Stock.Commands.StockOutput;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Exceptions;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Tests.Stock;

public class StockOutputCommandHandlerTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IProductBatchRepository> _batches = new();
    private readonly Mock<IStockMovementRepository> _movements = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Product _product = new() { Name = "Arroz", Sku = "ARZ-01" };
    private readonly Guid _userId = Guid.NewGuid();

    private StockOutputCommandHandler CreateHandler() =>
        new(_products.Object, _batches.Object, _movements.Object, _uow.Object);

    private void SetupBatches(params ProductBatch[] batches)
    {
        _products.Setup(x => x.GetByIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_product);
        _batches.Setup(x => x.GetAvailableBatchesByProductIdAsync(_product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(batches);
    }

    [Fact]
    public async Task Deve_falhar_quando_estoque_insuficiente()
    {
        SetupBatches(new ProductBatch { ProductId = _product.Id, Quantity = 5 });

        var result = await CreateHandler().Handle(
            new StockOutputCommand(new StockOutputDto { ProductId = _product.Id, Quantity = 10 }, _userId), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INSUFFICIENT_STOCK");
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Deve_consumir_lotes_na_ordem_recebida_FEFO_e_gerar_uma_movimentacao_por_lote()
    {
        var vencePrimeiro = new ProductBatch { ProductId = _product.Id, BatchNumber = "L1", Quantity = 4 };
        var venceDepois = new ProductBatch { ProductId = _product.Id, BatchNumber = "L2", Quantity = 10 };
        SetupBatches(vencePrimeiro, venceDepois);

        var registered = new List<StockMovement>();
        _movements.Setup(x => x.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()))
            .Callback<StockMovement, CancellationToken>((m, _) => registered.Add(m));

        var result = await CreateHandler().Handle(
            new StockOutputCommand(new StockOutputDto { ProductId = _product.Id, Quantity = 6 }, _userId), default);

        result.IsSuccess.Should().BeTrue();
        vencePrimeiro.Quantity.Should().Be(0);
        venceDepois.Quantity.Should().Be(8);
        registered.Should().HaveCount(2);
        registered.Should().AllSatisfy(m =>
        {
            m.Type.Should().Be(MovementType.Output);
            m.UserId.Should().Be(_userId);
        });
        registered.Select(m => m.Quantity).Should().Equal(4, 2);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Deve_falhar_quando_produto_nao_existe()
    {
        var result = await CreateHandler().Handle(
            new StockOutputCommand(new StockOutputDto { ProductId = Guid.NewGuid(), Quantity = 1 }, _userId), default);

        result.ErrorCode.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Deve_falhar_sem_usuario_identificado()
    {
        var result = await CreateHandler().Handle(
            new StockOutputCommand(new StockOutputDto { ProductId = _product.Id, Quantity = 1 }, Guid.Empty), default);

        result.ErrorCode.Should().Be("UNAUTHORIZED");
    }

    // ---- Retry em conflito de concorrência ----

    private StockOutputCommand OutputOf(int quantity) =>
        new(new StockOutputDto { ProductId = _product.Id, Quantity = quantity }, _userId);

    /// <summary>A cada leitura devolve um lote novo, como o banco faria após DiscardChanges.</summary>
    private void SetupFreshBatchPerRead(params int[] quantitiesPerRead)
    {
        var reads = 0;
        _products.Setup(x => x.GetByIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_product);
        _batches.Setup(x => x.GetAvailableBatchesByProductIdAsync(_product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[]
            {
                new ProductBatch { ProductId = _product.Id, Quantity = quantitiesPerRead[Math.Min(reads++, quantitiesPerRead.Length - 1)] }
            });
    }

    [Fact]
    public async Task Deve_repetir_a_saida_apos_conflito_de_concorrencia_e_concluir()
    {
        SetupFreshBatchPerRead(10, 9);
        _uow.SetupSequence(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException("conflito"))
            .ReturnsAsync(1);

        var result = await CreateHandler().Handle(OutputOf(1), default);

        result.IsSuccess.Should().BeTrue();
        _uow.Verify(x => x.DiscardChanges(), Times.Once);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        _batches.Verify(x => x.GetAvailableBatchesByProductIdAsync(_product.Id, It.IsAny<CancellationToken>()), Times.Exactly(2),
            "a nova tentativa precisa reler os saldos do banco");
    }

    [Fact]
    public async Task Deve_devolver_estoque_insuficiente_se_o_saldo_acabou_durante_o_conflito()
    {
        SetupFreshBatchPerRead(5, 0);
        _uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException("conflito"));

        var result = await CreateHandler().Handle(OutputOf(5), default);

        result.ErrorCode.Should().Be("INSUFFICIENT_STOCK");
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Deve_desistir_apos_o_limite_de_tentativas_e_propagar_o_conflito()
    {
        SetupFreshBatchPerRead(10);
        _uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException("conflito"));

        var act = () => CreateHandler().Handle(OutputOf(1), default);

        await act.Should().ThrowAsync<ConcurrencyConflictException>();
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Exactly(StockOutputCommandHandler.MaxAttempts));
        _uow.Verify(x => x.DiscardChanges(), Times.Exactly(StockOutputCommandHandler.MaxAttempts - 1));
    }

    [Fact]
    public async Task Nao_deve_repetir_em_conflitos_que_nao_sao_de_concorrencia()
    {
        SetupFreshBatchPerRead(10);
        _uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("chave única duplicada"));

        var act = () => CreateHandler().Handle(OutputOf(1), default);

        await act.Should().ThrowAsync<ConflictException>();
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(x => x.DiscardChanges(), Times.Never);
    }
}
