using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockManager.Domain.Exceptions;
using StockManager.Domain.Interfaces;
using StockManager.Infrastructure.Context;

namespace StockManager.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    // Códigos de erro do SQL Server para violação de índice/constraint única.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly StockManagerDbContext _dbContext;

    public UnitOfWork(StockManagerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> CommitAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "Os dados foram alterados por outra operação ao mesmo tempo. Recarregue e tente novamente.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            throw new ConflictException("Já existe um registro com os mesmos dados únicos.", ex);
        }
    }

    public void DiscardChanges() => _dbContext.ChangeTracker.Clear();
}
