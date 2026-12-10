using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Users;
using StockManager.Application.Interfaces;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Result<UserListItemDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserListItemDto>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdIncludingInactiveAsync(request.Id, cancellationToken);
        if (user == null)
            return Result<UserListItemDto>.Failure("Usuário não encontrado.", "NOT_FOUND");

        var newRole = Enum.Parse<UserRole>(request.Dto.Role, ignoreCase: true);

        // Evita que o administrador logado se tranque fora do sistema.
        if (user.Id == request.CurrentUserId && (!request.Dto.IsActive || newRole != UserRole.Admin))
            return Result<UserListItemDto>.Failure("Você não pode desativar nem remover o perfil de administrador do seu próprio usuário.", "FORBIDDEN_SELF_CHANGE");

        var email = request.Dto.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(email, user.Id, cancellationToken))
            return Result<UserListItemDto>.Failure("Já existe outro usuário com este e-mail.", "CONFLICT");

        user.Name = request.Dto.Name.Trim();
        user.Email = email;
        user.Role = newRole;
        user.Active = request.Dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = request.CurrentUserId;

        if (!string.IsNullOrWhiteSpace(request.Dto.Password))
            user.PasswordHash = _passwordHasher.Hash(request.Dto.Password);

        _userRepository.Update(user);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<UserListItemDto>.Success(UserMapper.ToDto(user));
    }
}
