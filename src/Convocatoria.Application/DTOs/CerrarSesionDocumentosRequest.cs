using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Documents;

public sealed class CerrarSesionDocumentosRequest
{
    [Required]
    public string CodigoInscripcion { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public IReadOnlyCollection<string> TiposDocumento { get; init; } = Array.Empty<string>();
}
