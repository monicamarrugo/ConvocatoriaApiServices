using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Authentication;

public sealed class AuthenticationService(
    IUserRepository users,
    IPasswordService passwords,
    ITokenService tokens)
{
    public async Task<TokenResult?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedUserName = request.UserName.Trim().ToUpperInvariant();
        var user = await users.FindByUserNameAsync(normalizedUserName, cancellationToken);

        if (user is null || !user.IsActive || !passwords.Verify(user, user.PasswordHash, request.Password))
        {
            return null;
        }

        var roles = user.UserRoles.Select(userRole => userRole.Role.Name).ToArray();
        var result = tokens.Create(user, roles);
        user.RegisterSuccessfulLogin();
        await users.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<TokenResult?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = RefreshToken.Hash(request.RefreshToken);
        var user = await users.FindByRefreshTokenHashAsync(tokenHash, cancellationToken);
        var storedToken = user?.RefreshTokens.SingleOrDefault(token => token.TokenHash == tokenHash);

        if (user is null || !user.IsActive || storedToken is null || !storedToken.IsActive(DateTimeOffset.UtcNow))
        {
            return null;
        }

        storedToken.Revoke();
        var roles = user.UserRoles.Select(userRole => userRole.Role.Name).ToArray();
        var result = tokens.Create(user, roles);
        await users.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<bool> RevokeAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = RefreshToken.Hash(request.RefreshToken);
        var user = await users.FindByRefreshTokenHashAsync(tokenHash, cancellationToken);
        var storedToken = user?.RefreshTokens.SingleOrDefault(token => token.TokenHash == tokenHash);
        if (storedToken is null)
        {
            return false;
        }

        storedToken.Revoke();
        await users.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || !passwords.Verify(user, user.PasswordHash, request.CurrentPassword))
        {
            return false;
        }

        user.ChangePassword(passwords.Hash(user, request.NewPassword));
        user.RevokeAllRefreshTokens();
        await users.SaveChangesAsync(cancellationToken);
        return true;
    }
}
