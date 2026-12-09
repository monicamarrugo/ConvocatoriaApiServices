namespace Convocatoria.Domain.Entities;

public sealed class ResultadoEtapa
{
    public long Id { get; set; }
    public long ConvocatoriaEtapaId { get; set; }
    public string CodigoInscripcion { get; set; } = string.Empty;
    public string? Decision { get; set; }
    public decimal? Puntaje { get; set; }
    public string Justificacion { get; set; } = string.Empty;
    public Guid UsuarioEvaluadorId { get; set; }
    public DateTimeOffset FechaResultado { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
    public ConvocatoriaEtapa ConvocatoriaEtapa { get; set; } = null!;
    public ResultadoEtapaActa? Acta { get; set; }
    public RectificacionResultadoEtapa? Rectificacion { get; set; }
}
