using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services.Interfaces;
using Convocatoria.Application.Documents;
using ConvocatoriaServices.Context.Application;
using ConvocatoriaServices.Models;
using Microsoft.EntityFrameworkCore;

namespace ConvocatoriaApiServices.Services
{
    public class DocumentoService : IDocumentoService
    {
        private readonly ApplicationDbContext _context;
        public DocumentoService(ApplicationDbContext context)
        {
           this._context = context;
        }
        public List<Documento> ListDocumento(string codigoInscripcion)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try { 
                List<Documento> documentos =
                    _context.Documentos
                    .AsNoTracking()
                    .Include(t=>t.TipoDocumento)
                    .ThenInclude(s => s.Subtipos)
                    .Where(d => d.codigo_inscripcion.Equals(codigoInscripcion))
                    .ToList();
                return documentos;
            }catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public RtaTransaccion SaveDocumento(DocumentoUploadedDto datosDocumento)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                if (!CanModifyDocuments(datosDocumento.codigoInscripcion))
                {
                    rta.error = "SI";
                    rta.errorDetail = "La inscripción no permite modificar documentos.";
                    return rta;
                }

                Documento documento;
                if (datosDocumento.idDocumento > 0)
                {
                    var existingDocument = _context.Documentos.SingleOrDefault(documento =>
                        documento.id_documento == datosDocumento.idDocumento
                        && documento.codigo_inscripcion == datosDocumento.codigoInscripcion);

                    if (existingDocument is null)
                    {
                        rta.error = "SI";
                        rta.errorDetail = "No se encontró el documento que se desea actualizar para esta inscripción.";
                        return rta;
                    }

                    documento = existingDocument;
                }
                else
                {
                    documento = new Documento
                    {
                        codigo_inscripcion = datosDocumento.codigoInscripcion
                    };
                    _context.Documentos.Add(documento);
                }

                documento.tipo_documento = datosDocumento.tipoDocumento;
                documento.contenido = datosDocumento.ruta;
                documento.subtipo_documento = datosDocumento.subtipoDocumento;

                _context.SaveChanges();
                rta.error = "NO";
                rta.mensaje = datosDocumento.idDocumento > 0
                    ? "Documento actualizado con éxito."
                    : "Documento guardado con éxito.";
                return rta;
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public FinalizacionInscripcionResult FinalizeRegistration(string codigoInscripcion)
        {
            var registrationCode = codigoInscripcion.Trim().ToUpperInvariant();
            var registration = _context.Inscripcion_Convocatorias
                .Include(item => item.Participante)
                .SingleOrDefault(item => item.codigo == registrationCode);

            if (registration?.Participante is null)
            {
                return new FinalizacionInscripcionResult
                {
                    ErrorMessage = "No se encontró la inscripción."
                };
            }

            var requiredDocumentTypes = _context.Tipo_Documentos
                .AsNoTracking()
                .Where(item => item.obligatorio)
                .Select(item => new { item.codigo, item.nombre })
                .ToList();

            if (requiredDocumentTypes.Count == 0)
            {
                return new FinalizacionInscripcionResult
                {
                    ErrorMessage = "No hay requisitos mínimos configurados."
                };
            }

            var uploadedDocuments = _context.Documentos
                .AsNoTracking()
                .Include(item => item.TipoDocumento)
                .ThenInclude(item => item.Subtipos)
                .Where(item => item.codigo_inscripcion == registrationCode)
                .ToList();
            var uploadedTypeCodes = uploadedDocuments
                .Select(item => item.tipo_documento)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingRequiredTypes = requiredDocumentTypes
                .Where(item => !uploadedTypeCodes.Contains(item.codigo))
                .Select(item => item.nombre)
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (missingRequiredTypes.Length > 0)
            {
                return new FinalizacionInscripcionResult
                {
                    ErrorMessage = "Aún faltan requisitos mínimos por cargar.",
                    MissingRequiredDocumentTypes = missingRequiredTypes
                };
            }

            var uploadedDocumentTypes = uploadedDocuments
                .Select(item =>
                {
                    var typeName = item.TipoDocumento?.nombre ?? item.tipo_documento;
                    var subtypeName = string.IsNullOrWhiteSpace(item.subtipo_documento)
                        ? null
                        : item.TipoDocumento?.Subtipos?
                            .FirstOrDefault(subtype => subtype.codigo == item.subtipo_documento)?.nombre;
                    return string.IsNullOrWhiteSpace(subtypeName)
                        ? typeName
                        : $"{typeName} - {subtypeName}";
                })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var wasAlreadyFinalized = registration.finalizada;

            if (!wasAlreadyFinalized)
            {
                registration.finalizada = true;
                _context.SaveChanges();
            }

            return new FinalizacionInscripcionResult
            {
                Succeeded = true,
                AlreadyFinalized = wasAlreadyFinalized,
                Email = registration.Participante.email,
                FullName = $"{registration.Participante.nombres} {registration.Participante.apellidos}".Trim(),
                UploadedDocumentTypes = uploadedDocumentTypes
            };
        }

        public bool DeleteDocumento(int idDocumento)
        {

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                var documento = _context.Documentos.Find(idDocumento);
                if (documento == null)
                {
                    return false;
                }
                if (!CanModifyDocuments(documento.codigo_inscripcion))
                {
                    return false;
                }


                _context.Documentos.Remove(documento);
                _context.SaveChanges();
                rta.error = "NO";
                rta.mensaje = "Documento eliminado con exito!";
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        private bool CanModifyDocuments(string registrationCode)
        {
            var normalizedCode = registrationCode.Trim().ToUpperInvariant();
            var state = _context.Inscripcion_Convocatorias
                .AsNoTracking()
                .Where(item => item.codigo == normalizedCode)
                .Select(item => new
                {
                    item.finalizada,
                    item.Convocatoria.fecha_inicio,
                    item.Convocatoria.fecha_fin
                })
                .SingleOrDefault();
            if (state is null || state.finalizada)
            {
                return false;
            }

            var today = DateTime.Today;
            return state.fecha_inicio.Date <= today && today <= state.fecha_fin.Date;
        }
    }
}
