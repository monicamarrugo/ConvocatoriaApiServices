namespace Convocatoria.Domain.Entities;

public sealed class Reclamacion
{
    public long Id { get; set; }
    public string Radicado { get; set; } = string.Empty;
    public long ConvocatoriaEtapaId { get; set; }
    public string CodigoInscripcion { get; set; } = string.Empty;
    public string Argumentacion { get; set; } = string.Empty;
    public string? AdjuntoNombreOriginal { get; set; }
    public string? AdjuntoNombreAlmacenado { get; set; }
    public string? AdjuntoRutaRelativa { get; set; }
    public string? AdjuntoTipoContenido { get; set; }
    public long? AdjuntoTamano { get; set; }
    public string? AdjuntoHashSha256 { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? SentidoRespuesta { get; set; }
    public string? ObservacionRespuesta { get; set; }
    public Guid? UsuarioDecisionRespuestaId { get; set; }
    public DateTimeOffset? FechaDecisionRespuesta { get; set; }
    public DateTimeOffset FechaRadicacion { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
    public ConvocatoriaEtapa ConvocatoriaEtapa { get; set; } = null!;
    public RespuestaReclamacion? Respuesta { get; set; }
    public AutorizacionRectificacionResultado? AutorizacionRectificacion { get; set; }
    public RectificacionResultadoEtapa? Rectificacion { get; set; }
}
