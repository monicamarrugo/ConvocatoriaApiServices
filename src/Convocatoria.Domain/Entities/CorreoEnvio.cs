namespace Convocatoria.Domain.Entities;

public sealed class CorreoEnvio
{
    public long Id { get; set; }
    public string CodigoInscripcion { get; set; } = string.Empty;
    public string TipoCorreo { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public DateTimeOffset FechaIntento { get; set; }
    public DateTimeOffset? FechaEnvio { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? DetalleError { get; set; }
}
