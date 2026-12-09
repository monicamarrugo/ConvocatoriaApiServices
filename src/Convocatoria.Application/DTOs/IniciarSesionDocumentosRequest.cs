using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Documents;

public sealed class IniciarSesionDocumentosRequest
{
    [Required]
    public string CodigoInscripcion { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;
}
