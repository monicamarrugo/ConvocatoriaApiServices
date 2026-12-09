namespace Convocatoria.Domain.Entities;

public sealed class RubricaCompetenciaAcademica
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Version { get; set; }
    public decimal PuntajeMinimo { get; set; }
    public bool Activa { get; set; }
    public ICollection<RubricaCompetenciaAcademicaItem> Items { get; set; } = [];
}
