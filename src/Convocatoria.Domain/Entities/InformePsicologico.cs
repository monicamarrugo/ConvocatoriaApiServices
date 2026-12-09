namespace Convocatoria.Domain.Entities;

public sealed class InformePsicologico
{
    public string CodigoInscripcion { get; set; } = string.Empty;
    public string NombreOriginal { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public long Tamano { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public Guid UsuarioCargaId { get; set; }
    public DateTimeOffset FechaCarga { get; set; }
}
