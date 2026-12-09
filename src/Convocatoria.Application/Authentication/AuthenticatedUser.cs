namespace Convocatoria.Application.Authentication;

public sealed record AuthenticatedUser(
    Guid Id,
    string UserName,
    string Email,
    IReadOnlyCollection<string> Roles,
    bool MustChangePassword,
    int? CommissionId,
    string? ParticipantIdentification);
