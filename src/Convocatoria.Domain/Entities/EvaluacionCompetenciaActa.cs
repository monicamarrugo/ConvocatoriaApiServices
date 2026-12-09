namespace Convocatoria.Domain.Entities;

public sealed class EvaluacionCompetenciaActa
{
    public long Id { get; set; }
    public int EvaluacionId { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string NombreAlmacenado { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public long Tamano { get; set; }
    public byte[] HashSha256 { get; set; } = [];
    public Guid UsuarioCargaId { get; set; }
    public DateTimeOffset FechaCarga { get; set; }
    public ConvocatoriaApiServices.Models.Evaluacion_Competencia Evaluacion { get; set; } = null!;
}
