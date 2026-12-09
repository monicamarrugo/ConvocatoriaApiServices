namespace Convocatoria.Domain.Entities;

public sealed class ActaConsolidadaEtapa
{
    public bool EsDefinitiva { get; set; }
    public long Id { get; set; }
    public long ConvocatoriaEtapaId { get; set; }
    public int Version { get; set; }
    public string NombreGenerado { get; set; } = string.Empty;
    public string RutaGenerada { get; set; } = string.Empty;
    public long TamanoGenerado { get; set; }
    public string HashGenerado { get; set; } = string.Empty;
    public string HashFuente { get; set; } = string.Empty;
    public int CantidadResultados { get; set; }
    public int CantidadPendientes { get; set; }
    public Guid UsuarioGeneracionId { get; set; }
    public DateTimeOffset FechaGeneracion { get; set; }
    public string? NombreFirmado { get; set; }
    public string? RutaFirmada { get; set; }
    public long? TamanoFirmado { get; set; }
    public string? HashFirmado { get; set; }
    public Guid? UsuarioCargaFirmadoId { get; set; }
    public DateTimeOffset? FechaCargaFirmado { get; set; }
    public ConvocatoriaEtapa ConvocatoriaEtapa { get; set; } = null!;
    public ICollection<ActaConsolidadaEtapaDetalle> Detalles { get; set; } = [];
}
