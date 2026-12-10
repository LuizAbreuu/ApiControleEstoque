using FluentAssertions;
using Moq;
using StockManager.Application.UseCases.Products.Commands.DeleteProduct;
using StockManager.Domain.Entities;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Tests.Products;

public class DeleteProductCommandHandlerTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IProductBatchRepository> _batches = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Product _product = new() { Name = "Leite", Sku = "LT-1" };

    public DeleteProductCommandHandlerTests()
    {
        _products.Setup(x => x.GetByIdAsync(_product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_product);
    }

    private void SetupStock(int quantity) =>
        _batches.Setup(x => x.GetStockByProductIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [_product.Id] = quantity });

    [Fact]
    public async Task Nao_exclui_produto_com_saldo()
    {
        SetupStock(3);

        var result = await new DeleteProductCommandHandler(_products.Object, _batches.Object, _uow.Object)
            .Handle(new DeleteProductCommand(_product.Id, Guid.NewGuid()), default);

        result.ErrorCode.Should().Be("PRODUCT_HAS_STOCK");
        _products.Verify(x => x.Delete(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task Exclui_logicamente_produto_sem_saldo()
    {
        SetupStock(0);

        var result = await new DeleteProductCommandHandler(_products.Object, _batches.Object, _uow.Object)
            .Handle(new DeleteProductCommand(_product.Id, Guid.NewGuid()), default);

        result.IsSuccess.Should().BeTrue();
        _products.Verify(x => x.Delete(_product), Times.Once);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
