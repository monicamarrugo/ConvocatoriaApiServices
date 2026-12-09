using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaServices.Models;
using Convocatoria.Application.Documents;

namespace ConvocatoriaApiServices.Services.Interfaces
{
    public interface IConvocatoriaService
    {
        public List<global::ConvocatoriaServices.Models.Convocatoria> GetAllConvocatorias();
        public ConvocatoriaDto EstadoConvocatoria(int IdConvocatoria);
        public bool EstaActiva(int idConvocatoria);
        public bool EstaActivaParaInscripcion(string codigoInscripcion);
        public DocumentUploadAvailability GetDocumentUploadAvailability(string codigoInscripcion);

        public EvaluacionDto GetCompentenciasAcademicas();

        public RtaTransaccion SaveEvalucionCompetencia(EvaluacionDto dtoEvaluacion);

        public EvaluacionDto GetCompentenciasPonderadas(string codigoInscripcion);

        public RtaTransaccion SavePromedioCompetencia(ConsolidadoCompetenciaDto dtoConsolidado);

        public List<EvaluacionDto> GetEvalCompentenciasInscripcion(string codigoInscripcion);

        public List<ConsolidadoCompetenciaDto> GetCompentenciasConsolidado(
            List<string> perfiles,
            int codigoConvocatoria);
    }
}
