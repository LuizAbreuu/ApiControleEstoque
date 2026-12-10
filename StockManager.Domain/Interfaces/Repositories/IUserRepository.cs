using StockManager.Domain.Entities;
using StockManager.Domain.Models;

namespace StockManager.Domain.Interfaces.Repositories;

public interface IUserRepository : IBaseRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica se o e-mail já está em uso, incluindo usuários inativos.
    /// </summary>
    Task<bool> ExistsByEmailAsync(string email, Guid? ignoreUserId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca um usuário pelo Id, inclusive inativos (para gestão de usuários).
    /// </summary>
    Task<User?> GetByIdIncludingInactiveAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista paginada de usuários, inclusive inativos.
    /// </summary>
    Task<PagedResult<User>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
