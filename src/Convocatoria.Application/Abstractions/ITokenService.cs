using Convocatoria.Application.Authentication;
using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Abstractions;

public interface ITokenService
{
    TokenResult Create(User user, IReadOnlyCollection<string> roles);
}
