namespace Convocatoria.Domain.Entities;

public sealed class ActaConsolidadaEtapaDetalle
{
    public long Id { get; set; }
    public long ActaConsolidadaEtapaId { get; set; }
    public long ResultadoEtapaId { get; set; }
    public int Orden { get; set; }
    public string CodigoPerfil { get; set; } = string.Empty;
    public string CodigoInscripcion { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string Facultad { get; set; } = string.Empty;
    public string Programa { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public decimal? Puntaje { get; set; }
    public ActaConsolidadaEtapa ActaConsolidadaEtapa { get; set; } = null!;
    public ResultadoEtapa ResultadoEtapa { get; set; } = null!;
}
