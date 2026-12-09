using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using Convocatoria.Application.StageResults;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Context.Application;
using ConvocatoriaServices.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ConvocatoriaApiServices.Services
{
    public class InscripicionService : IInscripcionService
    {
        private static readonly HashSet<string> TiposDiscapacidadPermitidos = new(StringComparer.Ordinal)
        {
            "Discapacidad física",
            "Discapacidad auditiva",
            "Discapacidad visual sordoceguera",
            "Discapacidad intelectual",
            "Discapacidad psicosocial (mental)",
            "Discapacidad múltiple"
        };

        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IConvocatoriaService _convocatoriaService;

        public InscripicionService(ApplicationDbContext context, IConfiguration configuration, IConvocatoriaService convocatoriaService)
        {
            _context = context;
            _configuration = configuration;
            _convocatoriaService = convocatoriaService;
        }
        public RtaTransaccion SaveInscripcion(InscripcionDto datosInscripcion)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                
                if (datosInscripcion == null)
                {
                    rta.error = "SI";
                    rta.errorDetail = "Datos inscripcion incompletos!";
                    return rta;
                }
                if (!_convocatoriaService.EstaActiva(datosInscripcion.codigoConvocatoria))
                {
                    rta.error = "SI";
                    rta.errorDetail = "La convocatoria no se encuentra habilitada para realizar inscripciones.";
                    return rta;
                }
                var codigoPais = datosInscripcion.codigoPais?.Trim() ?? string.Empty;
                var telefonoNacional = Regex.Replace(datosInscripcion.telefono?.Trim() ?? string.Empty, @"\s+", string.Empty);
                var telefonoInternacional = $"{codigoPais}{telefonoNacional}";
                if (!Regex.IsMatch(codigoPais, @"^\+[1-9]\d{0,3}$")
                    || !Regex.IsMatch(telefonoNacional, @"^\d{4,14}$")
                    || !Regex.IsMatch(telefonoInternacional, @"^\+[1-9]\d{6,14}$"))
                {
                    rta.error = "SI";
                    rta.errorDetail = "El código de país o el número de teléfono no tiene un formato válido.";
                    return rta;
                }
                var tipoDiscapacidad = datosInscripcion.tipoDiscapacidad?.Trim();
                if (datosInscripcion.discapacidad
                    && (string.IsNullOrWhiteSpace(tipoDiscapacidad)
                        || !TiposDiscapacidadPermitidos.Contains(tipoDiscapacidad)))
                {
                    rta.error = "SI";
                    rta.errorDetail = "Debe seleccionar un tipo de discapacidad válido.";
                    return rta;
                }
                var encontrado = _context.Inscripcion_Convocatorias.Any(i
                    => i.identificacion_participante.Trim()
                    .Equals(datosInscripcion.identificacion.Trim()) 
                    && i.codigo_convocatoria.Equals(datosInscripcion.codigoConvocatoria));

                if (encontrado)
                {
                    rta.error = "SI";
                    rta.errorDetail = String.Format("El participante con número de identificación {0} " +
                        "se encuentra inscrito a la convocatoria!", datosInscripcion.identificacion.Trim());
                    return rta;
                }
               Inscripcion_Convocatoria inscripcion = new Inscripcion_Convocatoria();
                inscripcion.codigo = CodeGenerate(datosInscripcion.codigoConvocatoria
                                    + datosInscripcion.identificacion);
                inscripcion.codigo_convocatoria = datosInscripcion.codigoConvocatoria;
                inscripcion.codigo_perfil = datosInscripcion.codigoPerfil;
                inscripcion.identificacion_participante = datosInscripcion.identificacion;
                inscripcion.Participante = new Participante
                {
                    identificacion = datosInscripcion.identificacion,
                    tipo_identificacion = datosInscripcion.tipoIdentificacion,
                    
                    nombres = datosInscripcion.nombres,
                    apellidos = datosInscripcion.apellidos,
                    email = datosInscripcion.email,
                    telefono = telefonoInternacional,
                    discapacidad = datosInscripcion.discapacidad,
                    tipo_discapacidad = datosInscripcion.discapacidad ? tipoDiscapacidad : null
                };

                _context.Inscripcion_Convocatorias.Add(inscripcion);
                _context.SaveChanges();

                rta.error = "NO";
                rta.mensaje = "Inscripción realizada con exito!";
                rta.respuesta = inscripcion.codigo;
                return rta;
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return rta;
            }
        }

        public Inscripcion_Convocatoria FindInscripcion(string codigoInscripcion)
        {
            try
            {
                var inscripcion =
                    _context.Inscripcion_Convocatorias
                        .Include(i => i.Participante)
                        .Include(i => i.Convocatoria)
                        .Where(i => i.codigo.Equals(codigoInscripcion))
                        .FirstOrDefault();
                
                return inscripcion;
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public List<DtoDocumentoMinimo> GetDocumentosMinimos(string codigoInscripcion)
        {
            List<DtoDocumentoMinimo> minimos = new List<DtoDocumentoMinimo>();
            try
            {
                
                var tiposMinimos = _context.Tipo_DocumentoMinimo
                    .Where(item => item.activo)
                    .OrderBy(item => item.orden)
                    .ThenBy(item => item.codigo_documento)
                    .ToList();

               
                    foreach (var tipo in tiposMinimos)
                    {
                        var documentoMinimos =
                         _context.Inscripcion_DocumentoMinimo.Include(dm => dm.Tipo_DocumentoMinimo)
                         .Where(i => i.codigo_inscripcion.Equals(codigoInscripcion) && i.codigo_documento.Equals(tipo.codigo_documento))
                         .FirstOrDefault();

                        if (documentoMinimos != null)
                        {
                            minimos.Add(new DtoDocumentoMinimo()
                            {
                                codigoInscripcion = codigoInscripcion,
                                codigoTipoDocumento = tipo.codigo_documento,
                                nombreTipoDocumento = documentoMinimos.Tipo_DocumentoMinimo.nombre_documento,
                                cumplido = documentoMinimos.cumplido,
                                no_cumplido = documentoMinimos.no_cumplido,
                                observacion = documentoMinimos.observacion
                            });
                        }
                        else
                        {
                        minimos.Add(new DtoDocumentoMinimo()
                        {
                            codigoInscripcion = codigoInscripcion,
                            codigoTipoDocumento = tipo.codigo_documento,
                            nombreTipoDocumento = tipo.nombre_documento,
                            cumplido = false,
                            no_cumplido = false
                        });
                    }
                    }
                

                return minimos;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public RtaTransaccion SaveRequerimientoMin(List<DtoDocumentoMinimo> documentoMinimo)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                if (documentoMinimo == null || documentoMinimo.Count == 0)
                {
                    rta.error = "SI";
                    rta.errorDetail = "Datos documento incompletos!";
                    return rta;
                }

                foreach (var documento in documentoMinimo)
                {
                    var requerimiento = _context.Inscripcion_DocumentoMinimo
                        .FirstOrDefault(item =>
                            item.codigo_inscripcion == documento.codigoInscripcion
                            && item.codigo_documento == documento.codigoTipoDocumento);

                    if (requerimiento is null)
                    {
                        requerimiento = new Inscripcion_DocumentoMinimo
                        {
                            codigo_inscripcion = documento.codigoInscripcion,
                            codigo_documento = documento.codigoTipoDocumento
                        };
                        _context.Inscripcion_DocumentoMinimo.Add(requerimiento);
                    }

                    requerimiento.cumplido = documento.cumplido;
                    requerimiento.no_cumplido = documento.no_cumplido;
                    requerimiento.cumple = documento.cumplido
                        ? true
                        : documento.no_cumplido
                            ? false
                            : null;
                    requerimiento.observacion = documento.observacion;
                }

                _context.SaveChanges();

                rta.error = "NO";
                rta.mensaje = "Verificación guardada con exito!";
                rta.respuesta = "";
                return rta;
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return rta;
            }
        }

        public Boolean ExistsInscripcion(string codigoInscripcion)
        {
            try
            {
                var existeInscripcion =
                     _context.Inscripcion_Convocatorias.Any(i => i.codigo.Equals(codigoInscripcion));

                return existeInscripcion;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public string CodeGenerate(string cadena)
        {
           var prefix =  _configuration.GetSection("CustomProperties").GetValue<String>("PefixCodeConvocatoria");
           var caracteres = _configuration.GetSection("CustomProperties").GetValue<String>("CaracterGenerator");
           var longitud = _configuration.GetSection("CustomProperties").GetValue<Int32>("sizeCode");
            
            StringBuilder codigo = new StringBuilder();
            StringBuilder codigoRandom = new StringBuilder();
            Random random = new Random();

            for (int i = 0; i < longitud; i++)
            {
                int indice = random.Next(caracteres.Length);
                codigoRandom.Append(caracteres[indice]);
            }
            codigo.Append(prefix);
            codigo.Append(cadena);
            codigo.Append(codigoRandom.ToString());

            return codigo.ToString();
        }


        public List<InscripcionDto> GetInscripcionByPerfil(String codigoPerfil, int codigoConvocatoria)
        {
            return _context.Inscripcion_Convocatorias.AsNoTracking()
                .Where(i => i.codigo_perfil == codigoPerfil
                    && i.codigo_convocatoria == codigoConvocatoria && i.finalizada)
                .Select(i => new InscripcionDto
                {
                    codigoInscripcion = i.codigo,
                    tipoIdentificacion = i.Participante.tipo_identificacion,
                    identificacion = i.Participante.identificacion,
                    nombres = i.Participante.nombres,
                    apellidos = i.Participante.apellidos,
                    codigoPerfil = i.codigo_perfil,
                    evaluado = _context.ResultadosEtapa.Any(result =>
                        result.CodigoInscripcion == i.codigo
                        && result.ConvocatoriaEtapa.CodigoConvocatoria == codigoConvocatoria
                        && result.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.MinimumRequirements
                        && (result.Decision == StageDecisions.Admitted || result.Decision == StageDecisions.NotAdmitted))
                })
                .ToList();
        }

        public List<Inscripcion_Convocatoria> GetInscripcionByPerfilAdmitidosPsico(
            String codigoPerfil,
            int codigoConvocatoria)
        {
            var listaInscripcion =
                    _context.Inscripcion_Convocatorias
                        .Include(c => c.Participante)
                        .Where(i =>
                            i.codigo_perfil.Equals(codigoPerfil)
                            && i.codigo_convocatoria == codigoConvocatoria
                            && i.admitido_psicologica == true)
                        .ToList();

            return listaInscripcion;
        }

        public List<InscripcionDto> GetAdmitidosHvByPerfil(String codigoPerfil, int codigoConvocatoria)
        {
            var etapaHojaVidaId = _context.ConvocatoriasEtapa
                .Where(item =>
                    item.CodigoConvocatoria == codigoConvocatoria
                    && item.CodigoTipoEtapa == Convocatoria.Application.StageResults.StageCodes.ResumeEvaluation)
                .Select(item => item.Id)
                .SingleOrDefault();
            if (etapaHojaVidaId == 0)
            {
                return [];
            }

            var codigosAdmitidos = _context.ResultadosEtapa
                .Where(item =>
                    item.ConvocatoriaEtapaId == etapaHojaVidaId
                    && item.Decision == Convocatoria.Application.StageResults.StageDecisions.Admitted)
                .Select(item => item.CodigoInscripcion);
            return _context.Inscripcion_Convocatorias
                .AsNoTracking()
                .Include(item => item.Participante)
                .Where(item =>
                    item.codigo_convocatoria == codigoConvocatoria
                    && item.codigo_perfil == codigoPerfil
                    && codigosAdmitidos.Contains(item.codigo))
                .Select(item => new InscripcionDto
                {
                    nombres = item.Participante.nombres,
                    apellidos = item.Participante.apellidos,
                    codigoInscripcion = item.codigo,
                    identificacion = item.identificacion_participante,
                    codigoPerfil = item.codigo_perfil
                })
                .ToList();
        }

        public List<EvaluadoDto> GetInscripcionDocumentoMinimoByPerfil(String codigoPerfil, int codigoConvocatoria)
        {
            List<EvaluadoDto> evaluados = new List<EvaluadoDto>();
            try
            {
                var listaInscripcion =
                   _context.Inscripcion_Convocatorias
                       .Include(c => c.Participante)
                       .Where(i =>
                           i.codigo_perfil.Equals(codigoPerfil)
                           && i.codigo_convocatoria == codigoConvocatoria)
                       .ToList();

                foreach (var inscripcion in listaInscripcion)
                {
                    var evaluacionInscrito =
                    _context.Inscripcion_DocumentoMinimo.Where(dm => dm.codigo_inscripcion.Equals(inscripcion.codigo)).ToList();

                    evaluados.Add(new EvaluadoDto()
                    {
                        codigoInscripcion = inscripcion.codigo,
                        evaluado = evaluacionInscrito.Any(ei => ei.codigo_documento.Equals("ADM")),
                        DID = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("DID")).Select(e => e.cumplido).FirstOrDefault(),
                        TPU = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("TPU")).Select(e => e.cumplido).FirstOrDefault(),
                        TMD = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("TMD")).Select(e => e.cumplido).FirstOrDefault(),
                        CED = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("CED")).Select(e => e.cumplido).FirstOrDefault(),
                        CEP = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("CEP")).Select(e => e.cumplido).FirstOrDefault(),
                        CCI = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("CCI")).Select(e => e.cumplido).FirstOrDefault(),
                        ADM = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("ADM")).Select(e => e.cumplido).FirstOrDefault(),
                        observacion = evaluacionInscrito.Where(ei=> ei.codigo_documento.Equals("ADM")).Select(e => e.observacion).FirstOrDefault()                     
                    }
                        );
                }
                   return evaluados;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }

            
        }

        public bool GetEvaluado(string codigoInscripcion)
        {
            try { 
                var evaluado = false;
                evaluado =
                             _context.Inscripcion_DocumentoMinimo
                             .Any(d => d.codigo_inscripcion.Equals(codigoInscripcion) && d.codigo_documento.Equals("ADM"));
                return evaluado;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }

}
