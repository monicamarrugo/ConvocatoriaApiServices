namespace Convocatoria.Domain.Entities;

public sealed class ResultadoEtapaActa
{
    public long Id { get; set; }
    public long ResultadoEtapaId { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string NombreAlmacenado { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public long Tamano { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public Guid UsuarioCargaId { get; set; }
    public DateTimeOffset FechaCarga { get; set; }
    public ResultadoEtapa ResultadoEtapa { get; set; } = null!;
}
