namespace Convocatoria.Domain.Entities;

public sealed class RubricaHojaVida
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Version { get; set; }
    public decimal PuntajeMinimo { get; set; }
    public bool Activa { get; set; }
    public ICollection<RubricaHojaVidaAspecto> Aspectos { get; set; } = [];
}

public sealed class RubricaHojaVidaAspecto
{
    public long Id { get; set; }
    public long RubricaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public decimal PuntajeMaximo { get; set; }
    public RubricaHojaVida Rubrica { get; set; } = null!;
    public ICollection<RubricaHojaVidaCategoria> Categorias { get; set; } = [];
}

public sealed class RubricaHojaVidaCategoria
{
    public long Id { get; set; }
    public long AspectoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public decimal PuntajeMaximoCategoria { get; set; }
    public string ModoSeleccion { get; set; } = string.Empty;
    public int CantidadMaximaProductos { get; set; }
    public bool RequiereNombreProducto { get; set; }
    public RubricaHojaVidaAspecto Aspecto { get; set; } = null!;
    public ICollection<RubricaHojaVidaCriterio> Criterios { get; set; } = [];
}

public sealed class RubricaHojaVidaCriterio
{
    public long Id { get; set; }
    public long CategoriaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public decimal PuntajePorProducto { get; set; }
    public RubricaHojaVidaCategoria Categoria { get; set; } = null!;
    public ICollection<RubricaHojaVidaCriterioCampo> Campos { get; set; } = [];
}

public sealed class RubricaHojaVidaCriterioCampo
{
    public long Id { get; set; }
    public long CriterioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public bool Requerido { get; set; }
    public int Orden { get; set; }
    public string? TextoAyuda { get; set; }
    public bool ReemplazaNombreProducto { get; set; }
    public bool Activo { get; set; }
    public RubricaHojaVidaCriterio Criterio { get; set; } = null!;
    public ICollection<RubricaHojaVidaCriterioCampoOpcion> Opciones { get; set; } = [];
}

public sealed class RubricaHojaVidaCriterioCampoOpcion
{
    public long Id { get; set; }
    public long CampoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activa { get; set; }
    public RubricaHojaVidaCriterioCampo Campo { get; set; } = null!;
}

public sealed class EvaluacionHojaVida
{
    public long Id { get; set; }
    public string CodigoInscripcion { get; set; } = string.Empty;
    public long RubricaId { get; set; }
    public decimal PuntajeTotal { get; set; }
    public bool Elegible { get; set; }
    public string ObservacionGeneral { get; set; } = string.Empty;
    public Guid UsuarioEvaluadorId { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
    public RubricaHojaVida Rubrica { get; set; } = null!;
    public ICollection<EvaluacionHojaVidaDetalle> Detalles { get; set; } = [];
}

public sealed class EvaluacionHojaVidaDetalle
{
    public long Id { get; set; }
    public long EvaluacionId { get; set; }
    public long CategoriaId { get; set; }
    public long CriterioId { get; set; }
    public int NumeroProducto { get; set; }
    public string? NombreProducto { get; set; }
    public decimal PuntajeAsignado { get; set; }
    public EvaluacionHojaVida Evaluacion { get; set; } = null!;
    public RubricaHojaVidaCategoria Categoria { get; set; } = null!;
    public RubricaHojaVidaCriterio Criterio { get; set; } = null!;
    public ICollection<EvaluacionHojaVidaDetalleCampo> Campos { get; set; } = [];
}

public sealed class EvaluacionHojaVidaDetalleCampo
{
    public long Id { get; set; }
    public long DetalleId { get; set; }
    public long CampoId { get; set; }
    public string Valor { get; set; } = string.Empty;
    public string TextoMostrado { get; set; } = string.Empty;
    public EvaluacionHojaVidaDetalle Detalle { get; set; } = null!;
    public RubricaHojaVidaCriterioCampo Campo { get; set; } = null!;
}
