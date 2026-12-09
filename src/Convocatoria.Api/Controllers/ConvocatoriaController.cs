using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services;
using ConvocatoriaApiServices.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Convocatoria.Domain.Security;
using Convocatoria.Application.Abstractions;

namespace ConvocatoriaApiServices.Controllers
{
    [Route("/api/[controller]")]
    public class ConvocatoriaController : ControllerBase
    {
        public IConvocatoriaService _convocatoriaService;
        public IComisionConvocatoriaService _comisionConvocatoriaService;
        private readonly ICommissionScopeService _commissionScope;
        public ConvocatoriaController(
            IConvocatoriaService convocatoriaService,
            IComisionConvocatoriaService comisionConvocatoriaService,
            ICommissionScopeService commissionScope)
        {
            this._convocatoriaService = convocatoriaService;
            _comisionConvocatoriaService = comisionConvocatoriaService;
            _commissionScope = commissionScope;
        }


        [HttpGet("listar")]
        public IActionResult GetListConvocatoria()
        {
            var convocatorias = this._convocatoriaService.GetAllConvocatorias();
            var today = DateTime.Today;
            return Ok(convocatorias
                .OrderByDescending(item => item.fecha_inicio)
                .ThenByDescending(item => item.codigo)
                .Select(item => new ConvocatoriaDto
                {
                    codigo = item.codigo,
                    nombre = item.nombre,
                    fechaInicio = item.fecha_inicio.ToString("yyyy-MM-dd"),
                    fechaFin = item.fecha_fin.ToString("yyyy-MM-dd"),
                    activo = item.fecha_inicio.Date <= today && today <= item.fecha_fin.Date
                }));
        }

        [HttpGet("listarComision")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListComision()
        {
            var commissions = this._comisionConvocatoriaService.GetAllComisionConvocatoria();
            if (!_commissionScope.HasGlobalScope)
            {
                commissions = commissions
                    .Where(commission => _commissionScope.CanAccessCommission(commission.id))
                    .ToList();
            }

            return Ok(commissions.Select(commission => new ComisionDto
            {
                id = commission.id,
                nombre = commission.nombre,
                facultad = commission.facultad,
                tipoUsuario = commission.tipoUsuario
            }));
        }

        [HttpGet("obtenerConvocatoria")]
        public IActionResult GetConvocatoriaIsActive(int idConvocatoria)
        {
            var convocatoria = this._convocatoriaService.EstadoConvocatoria(idConvocatoria);

           return Ok(convocatoria);
        }

        [HttpGet("listarCompetencias")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListCompetencias(string codigoInscripcion)
        {
            if (!_commissionScope.CanAccessRegistration(codigoInscripcion))
            {
                return Forbid();
            }

            var competencias = this._convocatoriaService.GetCompentenciasAcademicas();
            return Ok(competencias);
        }

        [HttpGet("listarPonderado")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListPonderado(string codigoInscripcion)
        {
            if (!_commissionScope.CanAccessRegistration(codigoInscripcion))
            {
                return Forbid();
            }

            var competencias = this._convocatoriaService.GetCompentenciasPonderadas(codigoInscripcion);
            return Ok(competencias);
        }

        [HttpPost("guardarEvaluacionCompetencias")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult SaveEvaluacionCompetencias([FromBody] EvaluacionDto dtoEvaluacion)
        {
            if (dtoEvaluacion?.cabeceraEvaluacion is null
                || !_commissionScope.CanAccessRegistration(dtoEvaluacion.cabeceraEvaluacion.codigoInscripicion)
                || !_commissionScope.CanAccessProfile(dtoEvaluacion.cabeceraEvaluacion.codigoPerfil))
            {
                return Forbid();
            }

            var respuesta = this._convocatoriaService.SaveEvalucionCompetencia(dtoEvaluacion);
            return Ok(respuesta);
        }

        [HttpPost("guardarConsolidadoCompetencias")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult SaveEvaluacionCompetencias([FromBody] ConsolidadoCompetenciaDto dtoEvaluacion)
        {
            if (dtoEvaluacion is null
                || !_commissionScope.CanAccessRegistration(dtoEvaluacion.codigo_inscripcion)
                || !_commissionScope.CanAccessProfile(dtoEvaluacion.codigoPerfil))
            {
                return Forbid();
            }

            var respuesta = this._convocatoriaService.SavePromedioCompetencia(dtoEvaluacion);
            return Ok(respuesta);
        }

        [HttpPost("listarConsolidadoCompetencias")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListConsolidadoCompetencias(
            [FromQuery] int codigoConvocatoria,
            [FromBody] List<String> listaPerfiles)
        {
            var competencias = this._convocatoriaService.GetCompentenciasConsolidado(
                listaPerfiles,
                codigoConvocatoria);
            return Ok(competencias);
        }

        [HttpGet("evaluacionCompetenciaCodigo")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListEvalCompetenciasByInscripcion(string codigoInscripcion)
        {
            if (!_commissionScope.CanAccessRegistration(codigoInscripcion))
            {
                return Forbid();
            }

            var competencias = this._convocatoriaService.GetEvalCompentenciasInscripcion(codigoInscripcion);
            return Ok(competencias);
        }
    }
}
