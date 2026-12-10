using FluentAssertions;
using Moq;
using StockManager.Application.DTOs.Stock;
using StockManager.Application.UseCases.Stock.Commands.StockEntry;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Tests.Stock;

public class StockEntryCommandHandlerTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IProductBatchRepository> _batches = new();
    private readonly Mock<IStockMovementRepository> _movements = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Product _product = new() { Name = "Feijão", Sku = "FJ-01" };
    private readonly DateTime _validade = DateTime.UtcNow.Date.AddMonths(6);

    public StockEntryCommandHandlerTests()
    {
        _products.Setup(x => x.GetByIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_product);
    }

    private StockEntryCommandHandler CreateHandler() =>
        new(_products.Object, _batches.Object, _movements.Object, _uow.Object);

    private StockEntryCommand Command(string batch, int qty, DateTime validade) =>
        new(new StockEntryDto { ProductId = _product.Id, BatchNumber = batch, Quantity = qty, ExpirationDate = validade }, Guid.NewGuid());

    [Fact]
    public async Task Deve_somar_quantidade_em_lote_existente_com_mesma_validade()
    {
        var existente = new ProductBatch { ProductId = _product.Id, BatchNumber = "L1", Quantity = 10, ExpirationDate = _validade };
        _batches.Setup(x => x.GetByProductIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { existente });

        var result = await CreateHandler().Handle(Command("L1", 5, _validade), default);

        result.IsSuccess.Should().BeTrue();
        existente.Quantity.Should().Be(15);
        _batches.Verify(x => x.AddAsync(It.IsAny<ProductBatch>(), It.IsAny<CancellationToken>()), Times.Never);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Deve_rejeitar_lote_existente_com_validade_diferente()
    {
        var existente = new ProductBatch { ProductId = _product.Id, BatchNumber = "L1", Quantity = 10, ExpirationDate = _validade };
        _batches.Setup(x => x.GetByProductIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { existente });

        var result = await CreateHandler().Handle(Command("L1", 5, _validade.AddDays(10)), default);

        result.ErrorCode.Should().Be("BATCH_EXPIRATION_MISMATCH");
        existente.Quantity.Should().Be(10);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Deve_criar_novo_lote_e_movimentacao_vinculada()
    {
        _batches.Setup(x => x.GetByProductIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ProductBatch>());
        ProductBatch? criado = null;
        StockMovement? movimento = null;
        _batches.Setup(x => x.AddAsync(It.IsAny<ProductBatch>(), It.IsAny<CancellationToken>()))
            .Callback<ProductBatch, CancellationToken>((b, _) => criado = b);
        _movements.Setup(x => x.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()))
            .Callback<StockMovement, CancellationToken>((m, _) => movimento = m);

        var result = await CreateHandler().Handle(Command(" L9 ", 7, _validade), default);

        result.IsSuccess.Should().BeTrue();
        criado.Should().NotBeNull();
        criado!.BatchNumber.Should().Be("L9");
        criado.Quantity.Should().Be(7);
        movimento!.ProductBatchId.Should().Be(criado.Id);
    }
}
