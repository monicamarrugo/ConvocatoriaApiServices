using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Models;

namespace ConvocatoriaApiServices.Services.Interfaces
{
    public interface IListasTiposBasicosService
    {
        List<Perfil> GetAllPerfiles();
        List<Tipo_Identificacion> GetAllTiposIdentificacion();
        List<Tipo_Documento> GetAllTiposDocumento();
        List<Tipo_DocumentoMinimo> GetAllTiposDocumentoMinimo();
        List<FacultadPerfil> GetAllFacultadPerfil(int? idComision);
    }
}
