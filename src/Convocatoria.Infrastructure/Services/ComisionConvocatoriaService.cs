using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;

namespace ConvocatoriaApiServices.Services
{
    public class ComisionConvocatoriaService: IComisionConvocatoriaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public ComisionConvocatoriaService(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }
        public List<Comision_Convocatoria> GetAllComisionConvocatoria()
        {
            try
            {
                var comisiones =
                     _context.Comision_Convocatorias
                         .OrderBy(c => c.id)
                         .Select(c => new Comision_Convocatoria
                         {
                             id = c.id,
                             nombre = c.nombre,
                             facultad = c.facultad ?? string.Empty,
                             usuario = c.usuario,
                             password = c.password,
                             tipoUsuario = c.tipoUsuario
                         })
                         .ToList();

                return comisiones;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

    }
}
