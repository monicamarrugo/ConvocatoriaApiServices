using System.ComponentModel.DataAnnotations;

namespace Convocatoria.Application.Documents;

public sealed class FinalizarInscripcionRequest
{
    [Required]
    public string CodigoInscripcion { get; init; } = string.Empty;
}
