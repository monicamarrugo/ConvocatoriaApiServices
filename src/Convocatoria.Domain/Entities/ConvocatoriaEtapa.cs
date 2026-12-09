namespace Convocatoria.Domain.Entities;

public sealed class ConvocatoriaEtapa
{
    public bool ResultadosPosterioresPublicados { get; set; }
    public DateTimeOffset? FechaPublicacionPosteriores { get; set; }
    public long Id { get; set; }
    public int CodigoConvocatoria { get; set; }
    public string CodigoTipoEtapa { get; set; } = string.Empty;
    public int Orden { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public bool Activa { get; set; }
    public bool ResultadosPublicados { get; set; }
    public DateTimeOffset? FechaPublicacion { get; set; }
    public Guid? UsuarioPublicacionId { get; set; }
    public bool ReclamacionesHabilitadas { get; set; }
    public DateTimeOffset? FechaInicioReclamaciones { get; set; }
    public DateTimeOffset? FechaFinReclamaciones { get; set; }
    public Guid? UsuarioConfiguracionReclamacionId { get; set; }
    public long? RubricaHojaVidaId { get; set; }
    public RubricaHojaVida? RubricaHojaVida { get; set; }
    public long? RubricaCompetenciaId { get; set; }
    public RubricaCompetenciaAcademica? RubricaCompetencia { get; set; }
    public TipoEtapa TipoEtapa { get; set; } = null!;
}
