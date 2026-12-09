using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Abstractions;

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string passwordHash, string password);
}
