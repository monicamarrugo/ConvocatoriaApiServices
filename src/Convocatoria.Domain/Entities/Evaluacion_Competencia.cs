using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Convocatoria.Domain.Entities;

namespace ConvocatoriaApiServices.Models
{
    [Table("evaluacion_competencia")]
    public class Evaluacion_Competencia
    {
        [Key]
        public int?  id { get; set; }
        public string codigo_inscripcion { get; set; }
        public string identificacion_evaluador { get; set; }
        public string nombre_evaluador { get; set; }
        public decimal total { get; set; }
        public string observacion { get; set; }
        public string codigo_perfil { get; set; }
        public long? rubrica_id { get; set; }
        public Guid? usuario_evaluador_id { get; set; }
        public DateTimeOffset fecha_creacion { get; set; }
        public DateTimeOffset fecha_actualizacion { get; set; }
        public RubricaCompetenciaAcademica? Rubrica { get; set; }
        public EvaluacionCompetenciaActa? Acta { get; set; }

        [JsonIgnore]
        public ICollection<Detalle_Evaluacion> Detalle_Evaluacion { get; set; } = [];
    }
}
