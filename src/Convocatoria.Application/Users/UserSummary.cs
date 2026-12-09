using Convocatoria.Domain.Security;

namespace Convocatoria.Application.Users;

public sealed record UserSummary(
    Guid Id,
    string UserName,
    string Email,
    bool IsActive,
    bool MustChangePassword,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastLoginAtUtc,
    int? CommissionId,
    string? ParticipantIdentification,
    IReadOnlyCollection<string> Roles)
{
    public static UserSummary From(User user) => new(
        user.Id,
        user.UserName,
        user.Email,
        user.IsActive,
        user.MustChangePassword,
        user.CreatedAtUtc,
        user.LastLoginAtUtc,
        user.CommissionId,
        user.ParticipantIdentification,
        user.UserRoles.Select(userRole => userRole.Role.Name).OrderBy(role => role).ToArray());
}
