using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Convocatoria.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Convocatoria.Domain.Security;

namespace ConvocatoriaApiServices.Controllers
{
    [Route("/api/[controller]")]
    public class InscripcionController : ControllerBase
    {
        private readonly IInscripcionService _inscripcionService;
        private readonly IApplicantNotificationService _notifications;
        private readonly ICommissionScopeService _commissionScope;
        private readonly ILogger<InscripcionController> _logger;
        public InscripcionController(
            IInscripcionService inscripcionService,
            IApplicantNotificationService notifications,
            ICommissionScopeService commissionScope,
            ILogger<InscripcionController> logger)
        {
            this._inscripcionService = inscripcionService;
            _notifications = notifications;
            _commissionScope = commissionScope;
            _logger = logger;
        }
        [HttpPost("inscribir")]
        public async Task<IActionResult> SaveInscripcion([FromBody] InscripcionDto datosInscripcion, CancellationToken cancellationToken)
        {
            var respuestaInscripcion = this._inscripcionService.SaveInscripcion(datosInscripcion);
            if (respuestaInscripcion.error == "NO" && !string.IsNullOrWhiteSpace(respuestaInscripcion.respuesta))
            {
                try
                {
                    var registration = _inscripcionService.FindInscripcion(respuestaInscripcion.respuesta);
                    await _notifications.RegistrationCreatedAsync(
                        datosInscripcion.email,
                        $"{datosInscripcion.nombres} {datosInscripcion.apellidos}".Trim(),
                        respuestaInscripcion.respuesta,
                        registration?.Convocatoria?.nombre ?? "Convocatoria",
                        registration?.Convocatoria?.fecha_inicio.Year ?? DateTime.Today.Year,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "La inscripción {RegistrationCode} fue creada, pero no se pudo enviar el correo.", respuestaInscripcion.respuesta);
                }
            }
            return Ok(respuestaInscripcion);            
        }
        [HttpGet("consultar")]
        public IActionResult GetInscripcion(string codigoInscripcion)
        {
            RtaTransaccion rta = new RtaTransaccion();
            InscripcionDto inscripcionDto = new InscripcionDto();
            try
            {
                var inscripcion = this._inscripcionService.FindInscripcion(codigoInscripcion);
                if(inscripcion != null)
                {
                    inscripcionDto.tipoIdentificacion = inscripcion.Participante.tipo_identificacion;
                    inscripcionDto.identificacion = inscripcion.Participante.identificacion;
                    inscripcionDto.nombres = inscripcion.Participante.nombres;
                    inscripcionDto.apellidos = inscripcion.Participante.apellidos;
                }
                rta.error = "NO";
                rta.respuesta = JsonConvert.SerializeObject(inscripcionDto);

                return Ok(inscripcionDto);
            }catch(Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }

        [HttpGet("inscripcionPerfil")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetInscripcionByPerfil(string codigoPerfil, int codigoConvocatoria)
        {
            if (!_commissionScope.CanAccessProfile(codigoPerfil))
            {
                return Forbid();
            }

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                return Ok(_inscripcionService.GetInscripcionByPerfil(codigoPerfil, codigoConvocatoria));
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }

        [HttpGet("consultarReqMinimos")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetInscripcionDocMinimos(string codigoInscripcion)
        {
            if (!_commissionScope.CanAccessRegistration(codigoInscripcion))
            {
                return Forbid();
            }

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                var inscripcion = this._inscripcionService.GetDocumentosMinimos(codigoInscripcion);
                rta.error = "NO";
                rta.respuesta = JsonConvert.SerializeObject(inscripcion);

                return Ok(inscripcion);
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }

        [HttpGet("consultarEvaluacionMinimos")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetInscripcionMinimosByPerfil(string codigoPerfil, int codigoConvocatoria)
        {
            if (!_commissionScope.CanAccessProfile(codigoPerfil))
            {
                return Forbid();
            }

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                var inscripcion = this._inscripcionService.GetInscripcionDocumentoMinimoByPerfil(
                    codigoPerfil,
                    codigoConvocatoria);
                rta.error = "NO";
                rta.respuesta = JsonConvert.SerializeObject(inscripcion);

                return Ok(inscripcion);
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }

        [HttpPost("guardarRequisito")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult SaveDocumentoMinimo([FromBody] List<DtoDocumentoMinimo> datosDocumento)
        {
            if (datosDocumento is null
                || !_commissionScope.CanAccessRegistrations(datosDocumento.Select(item => item.codigoInscripcion)))
            {
                return Forbid();
            }

            var respuestaInscripcion = this._inscripcionService.SaveRequerimientoMin(datosDocumento);
            return Ok(respuestaInscripcion);
        }

        [HttpGet("obtenerAdmitidosHV")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetAdmitidosHVByPerfil(string codigoPerfil, int codigoConvocatoria)
        {
            if (!_commissionScope.CanAccessProfile(codigoPerfil))
            {
                return Forbid();
            }

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                var inscripcion = this._inscripcionService.GetAdmitidosHvByPerfil(
                    codigoPerfil,
                    codigoConvocatoria);
                rta.error = "NO";
                rta.respuesta = JsonConvert.SerializeObject(inscripcion);

                return Ok(inscripcion);
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }
    }
}
