namespace Convocatoria.Domain.Entities;

public sealed class Aviso
{
    public long Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public string? NombreArchivo { get; set; }
    public byte[]? ContenidoArchivo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
    public Guid UsuarioCreacionId { get; set; }
    public Guid UsuarioActualizacionId { get; set; }
}
