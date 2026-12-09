using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Users;

public sealed record CreateUserRequest(
    [Required, MaxLength(80)] string UserName,
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(12), MaxLength(200)] string Password,
    [Required, MinLength(1)] IReadOnlyCollection<string> Roles,
    int? CommissionId = null,
    [MaxLength(20)] string? ParticipantIdentification = null,
    bool MustChangePassword = true);
