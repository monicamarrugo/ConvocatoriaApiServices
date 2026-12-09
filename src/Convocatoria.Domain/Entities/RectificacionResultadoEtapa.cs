namespace Convocatoria.Domain.Entities;

public sealed class RectificacionResultadoEtapa
{
    public string? EvaluacionOriginalJson { get; set; }
    public string? EvaluacionCorregidaJson { get; set; }
    public long Id { get; set; }
    public long ResultadoEtapaId { get; set; }
    public long ReclamacionId { get; set; }
    public string? DecisionOriginal { get; set; }
    public decimal? PuntajeOriginal { get; set; }
    public string JustificacionOriginal { get; set; } = string.Empty;
    public string? DecisionNueva { get; set; }
    public decimal? PuntajeNuevo { get; set; }
    public string ObservacionRectificacion { get; set; } = string.Empty;
    public Guid UsuarioRectificacionId { get; set; }
    public DateTimeOffset FechaRectificacion { get; set; }
    public ResultadoEtapa ResultadoEtapa { get; set; } = null!;
    public Reclamacion Reclamacion { get; set; } = null!;
}
