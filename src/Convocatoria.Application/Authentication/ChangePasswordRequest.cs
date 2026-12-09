using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Authentication;

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(12), MaxLength(200)] string NewPassword);
