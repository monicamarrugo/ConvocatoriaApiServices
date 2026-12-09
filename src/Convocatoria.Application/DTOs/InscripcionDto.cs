using ConvocatoriaServices.Models;

namespace ConvocatoriaApiServices.Models.Dtos
{
    public class InscripcionDto
    {
        public Int32 codigoConvocatoria { get; set;}
        public string codigoInscripcion { get; set; }
        public string codigoPerfil { get; set; }
        public String tipoIdentificacion { get; set; }
        public String identificacion { get; set; }
        public String nombres { get; set; }
        public String apellidos { get; set; }
        public String email { get; set; }
        public String telefono { get; set; }
        public String codigoPais { get; set; }
        public bool discapacidad { get; set; }
        public String? tipoDiscapacidad { get; set; }
        public bool evaluado { get; set; }
    }
}
