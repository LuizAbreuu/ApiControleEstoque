using FluentAssertions;
using Moq;
using StockManager.Application.DTOs.Stock;
using StockManager.Application.UseCases.Stock.Commands.StockOutput;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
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
}
