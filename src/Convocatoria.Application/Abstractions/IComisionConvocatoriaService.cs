using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Models;

namespace ConvocatoriaApiServices.Services.Interfaces
{
    public interface IComisionConvocatoriaService
    {
        public List<Comision_Convocatoria> GetAllComisionConvocatoria();
    }
}
