using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Authentication;

public sealed record RefreshTokenRequest([Required] string RefreshToken);
