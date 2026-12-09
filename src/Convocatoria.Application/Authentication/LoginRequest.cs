using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Authentication;

public sealed record LoginRequest(
    [Required, MaxLength(80)] string UserName,
    [Required, MinLength(8), MaxLength(200)] string Password);
