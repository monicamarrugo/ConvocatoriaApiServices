using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.Persistence;

internal sealed class UserRepository(SecurityDbContext dbContext) : IUserRepository
{
    public Task<User?> FindByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        dbContext.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(user => user.NormalizedUserName == normalizedUserName, cancellationToken);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        UsersWithSecurityData().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> FindByRefreshTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        UsersWithSecurityData().SingleOrDefaultAsync(
            user => user.RefreshTokens.Any(token => token.TokenHash == tokenHash),
            cancellationToken);

    public Task<Role?> FindRoleByNameAsync(string roleName, CancellationToken cancellationToken) =>
        dbContext.Roles.SingleOrDefaultAsync(role => role.Name == roleName, cancellationToken);

    public async Task<IReadOnlyCollection<User>> ListAsync(CancellationToken cancellationToken) =>
        await UsersWithSecurityData()
            .AsNoTracking()
            .OrderBy(user => user.UserName)
            .ToArrayAsync(cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(cancellationToken);

    public Task<bool> UserNameOrEmailExistsAsync(
        string normalizedUserName,
        string normalizedEmail,
        CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(
            user => user.NormalizedUserName == normalizedUserName || user.NormalizedEmail == normalizedEmail,
            cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken) =>
        await dbContext.Users.AddAsync(user, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<User> UsersWithSecurityData() =>
        dbContext.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .Include(user => user.RefreshTokens);
}
