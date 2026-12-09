namespace Convocatoria.Domain.Entities;

public sealed class RubricaCompetenciaAcademicaItem
{
    public long Id { get; set; }
    public long RubricaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Orden { get; set; }
    public decimal Peso { get; set; }
    public int ValorInferior { get; set; }
    public string DescripcionInferior { get; set; } = string.Empty;
    public int ValorMedio { get; set; }
    public string DescripcionMedio { get; set; } = string.Empty;
    public int ValorSuperior { get; set; }
    public string DescripcionSuperior { get; set; } = string.Empty;
    public RubricaCompetenciaAcademica Rubrica { get; set; } = null!;
}
