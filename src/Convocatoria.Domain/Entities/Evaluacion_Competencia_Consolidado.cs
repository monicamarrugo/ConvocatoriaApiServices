using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConvocatoriaApiServices.Models
{
    [Table("evaluacion_competencia_consolidado")]
    public class Evaluacion_Competencia_Consolidado
    {
        [Key]
        public int id { get; set; }
        public string codigo_inscripcion { get; set; }
        public decimal? total_ponderado { get; set; }
        public bool admitido { get; set; }

        public string codigo_perfil { get; set; }
        public int cantidad_evaluadores { get; set; }
        public bool vigente { get; set; }
        public Guid? usuario_consolidacion_id { get; set; }
        public DateTimeOffset fecha_consolidacion { get; set; }
    }
}
