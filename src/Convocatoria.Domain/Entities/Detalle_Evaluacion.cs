using ConvocatoriaServices.Models;
using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Convocatoria.Domain.Entities;

namespace ConvocatoriaApiServices.Models
{
    [Table("detalle_evaluacion")]
    public class Detalle_Evaluacion
    {
        [Key]
        public int? id { get; set; }
        public int? id_evaluacionCompetencia { get; set; }
        public Evaluacion_Competencia Evaluacion_Competencia { get; set; } = null!;
        public int? id_competencia { get; set; }
        public long? rubrica_item_id { get; set; }

        public CompentenciasAcademicas? CompentenciasAcademicas { get; set; }
        public int calificacionObtenida { get; set; }
        public decimal calificacionPonderada { get; set; }
        public RubricaCompetenciaAcademicaItem? RubricaItem { get; set; }

        
    }
}
