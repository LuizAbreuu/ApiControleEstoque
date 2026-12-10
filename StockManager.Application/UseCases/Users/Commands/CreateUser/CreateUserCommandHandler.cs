using MediatR;
using StockManager.Application.Common;
using StockManager.Application.DTOs.Users;
using StockManager.Application.Interfaces;
using StockManager.Domain.Entities;
using StockManager.Domain.Enums;
using StockManager.Domain.Interfaces;
using StockManager.Domain.Interfaces.Repositories;

namespace StockManager.Application.UseCases.Users.Commands.CreateUser;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Result<UserListItemDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public CreateUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserListItemDto>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Dto.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsByEmailAsync(email, null, cancellationToken))
            return Result<UserListItemDto>.Failure("Já existe um usuário com este e-mail.", "CONFLICT");

        var user = new User
        {
            Name = request.Dto.Name.Trim(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Dto.Password),
            Role = Enum.Parse<UserRole>(request.Dto.Role, ignoreCase: true),
            Active = request.Dto.IsActive,
            CreatedBy = request.CurrentUserId
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Result<UserListItemDto>.Success(UserMapper.ToDto(user));
    }
}
