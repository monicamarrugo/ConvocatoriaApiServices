using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConvocatoriaApiServices.Models
{
    [Table("tipo_documentomin")]
    public class Tipo_DocumentoMinimo
    {
        [Key]
        public string codigo_documento { get; set; }
        public string nombre_documento { get;set; }
        public int orden { get; set; }
        public bool permite_no_aplica { get; set; }
        public bool activo { get; set; } = true;

        public ICollection<Inscripcion_DocumentoMinimo> Inscripciones_DocumentoMinimo { get; set; } = new List<Inscripcion_DocumentoMinimo>();
    }
}
