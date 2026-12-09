using System.ComponentModel.DataAnnotations.Schema;
namespace Convocatoria.Domain.Entities;
[Table("correo_reintento_manual")]
public sealed class CorreoReintentoManual
{
 [Column("id")] public long Id { get; set; }
 [Column("correo_origen_id")] public long CorreoOrigenId { get; set; }
 [Column("correo_nuevo_id")] public long? CorreoNuevoId { get; set; }
 [Column("usuario_admin_id")] public Guid UsuarioAdminId { get; set; }
 [Column("estado")] public string Estado { get; set; } = "EN_PROCESO";
 [Column("fecha_inicio")] public DateTimeOffset FechaInicio { get; set; }
 [Column("fecha_fin")] public DateTimeOffset? FechaFin { get; set; }
 [Column("detalle_error")] public string? DetalleError { get; set; }
 [Column("asunto")] public string Asunto { get; set; } = "";
 [Column("cuerpo_html")] public string CuerpoHtml { get; set; } = "";
 [Column("cuerpo_texto")] public string? CuerpoTexto { get; set; }
}
