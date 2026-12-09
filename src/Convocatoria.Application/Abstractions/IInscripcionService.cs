using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaServices.Models;

namespace ConvocatoriaApiServices.Services.Interfaces
{
    public interface IInscripcionService
    {
        public RtaTransaccion SaveInscripcion(InscripcionDto datosInscripcion);
        public Inscripcion_Convocatoria FindInscripcion(String codigoInscripcion);

        public Boolean ExistsInscripcion(string codigoInscripcion);

        public string CodeGenerate(string cadena);

        public List<InscripcionDto> GetInscripcionByPerfil(String codigoPerfil, int codigoConvocatoria);
        public List<Inscripcion_Convocatoria> GetInscripcionByPerfilAdmitidosPsico(
            String codigoPerfil,
            int codigoConvocatoria);
        

        public List<DtoDocumentoMinimo> GetDocumentosMinimos(string codigoInscripcion);

        public RtaTransaccion SaveRequerimientoMin(List<DtoDocumentoMinimo> documentoMinimo);

        public bool GetEvaluado(string codigoInscripcion);
        public List<EvaluadoDto> GetInscripcionDocumentoMinimoByPerfil(String codigoPerfil, int codigoConvocatoria);

        public List<InscripcionDto> GetAdmitidosHvByPerfil(String codigoPerfil, int codigoConvocatoria);
    }
}
