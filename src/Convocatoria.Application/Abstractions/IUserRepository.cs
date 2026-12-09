using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> FindByRefreshTokenHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task<Role?> FindRoleByNameAsync(string roleName, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<User>> ListAsync(CancellationToken cancellationToken);
    Task<bool> AnyAsync(CancellationToken cancellationToken);
    Task<bool> UserNameOrEmailExistsAsync(string normalizedUserName, string normalizedEmail, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
