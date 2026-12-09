namespace Convocatoria.Domain.Entities;

public sealed class AutorizacionRectificacionResultado
{
    public long Id { get; set; }
    public long ReclamacionId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public Guid UsuarioAutorizacionId { get; set; }
    public DateTimeOffset FechaAutorizacion { get; set; }
    public Guid? UsuarioUsoId { get; set; }
    public DateTimeOffset? FechaUso { get; set; }
    public Reclamacion Reclamacion { get; set; } = null!;
}
