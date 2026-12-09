namespace Convocatoria.Domain.Entities;

public sealed class DocumentoPublicacionEtapa
{
    public bool EsPosteriorReclamaciones { get; set; }
    public long Id { get; set; }
    public long ConvocatoriaEtapaId { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string NombreAlmacenado { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public long Tamano { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public int Version { get; set; }
    public bool Activo { get; set; }
    public Guid UsuarioCargaId { get; set; }
    public DateTimeOffset FechaCarga { get; set; }
    public string? ResultadosFinalesJson { get; set; }
    public ConvocatoriaEtapa ConvocatoriaEtapa { get; set; } = null!;
}
