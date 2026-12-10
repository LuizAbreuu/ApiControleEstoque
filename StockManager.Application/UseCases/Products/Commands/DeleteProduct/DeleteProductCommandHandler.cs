using MediatR;
using StockManager.Application.Common;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, Result>
{
    private readonly IProductRepository _productRepository;
    private readonly IProductBatchRepository _productBatchRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteProductCommandHandler(
        IProductRepository productRepository,
        IProductBatchRepository productBatchRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _productBatchRepository = productBatchRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product == null || !product.Active)
            return Result.Failure("Produto não encontrado.", "NOT_FOUND");

        // Não permite excluir um produto que ainda tem saldo em estoque.
        var stock = await _productBatchRepository.GetStockByProductIdsAsync(new[] { product.Id }, cancellationToken);
        var currentStock = stock.GetValueOrDefault(product.Id);
        if (currentStock > 0)
        {
            return Result.Failure(
                $"Não é possível excluir um produto com saldo em estoque ({currentStock}). Registre a saída antes.",
                "PRODUCT_HAS_STOCK");
        }

        product.DeletedBy = request.UserId;
        _productRepository.Delete(product); // exclusão lógica (soft delete)
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
