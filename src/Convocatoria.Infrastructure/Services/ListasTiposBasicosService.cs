using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Context.Application;
using ConvocatoriaServices.Models;
using Microsoft.EntityFrameworkCore;

namespace ConvocatoriaApiServices.Services
{
    public class ListasTiposBasicosService : IListasTiposBasicosService
    {
        private readonly ApplicationDbContext _context;

        public ListasTiposBasicosService(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<Perfil> GetAllPerfiles()
        {
            return _context.Perfiles.OrderBy(p => p.codigo).ToList();
        }

        public List<Tipo_Identificacion> GetAllTiposIdentificacion() 
        {
            return _context.Tipo_Identificaciones.ToList();
        }

        public List<Tipo_Documento> GetAllTiposDocumento()
        {
            return _context.Tipo_Documentos.Include(t => t.Subtipos).ToList();
        }

        public List<Tipo_DocumentoMinimo> GetAllTiposDocumentoMinimo()
        {
            return _context.Tipo_DocumentoMinimo
                .Where(item => item.activo)
                .OrderBy(item => item.orden)
                .ThenBy(item => item.codigo_documento)
                .ToList();
        }

        public List<FacultadPerfil> GetAllFacultadPerfil(int? idComision)
        {
            var query = _context.FacultadPerfil.AsNoTracking();
            if (idComision.HasValue)
            {
                query = query.Where(profile => profile.id_comision == idComision.Value);
            }

            return query.OrderBy(profile => profile.perfil).ToList();
        }

    }
}
