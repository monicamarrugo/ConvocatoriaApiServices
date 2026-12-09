using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Identity;

namespace Convocatoria.Infrastructure.Authentication;

internal sealed class PasswordService(IPasswordHasher<User> passwordHasher) : IPasswordService
{
    public string Hash(User user, string password) => passwordHasher.HashPassword(user, password);

    public bool Verify(User user, string passwordHash, string password)
    {
        var result = passwordHasher.VerifyHashedPassword(user, passwordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
