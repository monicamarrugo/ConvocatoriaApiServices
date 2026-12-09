namespace Convocatoria.Domain.Entities;

public sealed class TipoEtapa
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool RequiereDecision { get; set; }
    public bool RequierePuntaje { get; set; }
    public bool RequiereActa { get; set; }
    public bool PermiteReclamacion { get; set; }
}
