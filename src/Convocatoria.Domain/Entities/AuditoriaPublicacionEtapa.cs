namespace Convocatoria.Domain.Entities;

public sealed class AuditoriaPublicacionEtapa
{
    public long Id { get; set; }
    public long ConvocatoriaEtapaId { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string? Detalle { get; set; }
    public Guid UsuarioId { get; set; }
    public DateTimeOffset Fecha { get; set; }
}
