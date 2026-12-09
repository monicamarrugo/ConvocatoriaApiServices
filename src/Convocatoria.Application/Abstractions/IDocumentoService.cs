using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaServices.Models;
using Convocatoria.Application.Documents;

namespace ConvocatoriaApiServices.Services.Interfaces
{
    public interface IDocumentoService
    {
        public RtaTransaccion SaveDocumento(DocumentoUploadedDto datosDocumento);
        public List<Documento> ListDocumento(string codigoInscripcion);
        public FinalizacionInscripcionResult FinalizeRegistration(string codigoInscripcion);

        public bool DeleteDocumento(int idDocumento);
    }
}
