namespace StockManager.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Descarta todas as alterações pendentes e entidades rastreadas, para que a próxima
    /// leitura venha do banco. Usado antes de repetir uma operação após conflito de concorrência.
    /// </summary>
    void DiscardChanges();
}
