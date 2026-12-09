namespace Convocatoria.Domain.Entities;

public sealed class RespuestaReclamacion
{
    public long Id { get; set; }
    public long ReclamacionId { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string NombreAlmacenado { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public long Tamano { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public Guid UsuarioRespuestaId { get; set; }
    public DateTimeOffset FechaRespuesta { get; set; }
    public bool Publicada { get; set; }
    public DateTimeOffset? FechaPublicacion { get; set; }
    public Reclamacion Reclamacion { get; set; } = null!;
}
