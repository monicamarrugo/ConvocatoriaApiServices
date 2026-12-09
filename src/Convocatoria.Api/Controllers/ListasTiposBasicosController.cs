using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Convocatoria.Domain.Security;
using Convocatoria.Application.Abstractions;

namespace ConvocatoriaApiServices.Controllers
{
    [Route("/api/[controller]")]
    public class ListasTiposBasicosController : ControllerBase
    {
        public IListasTiposBasicosService _tiposService;
        private readonly ICommissionScopeService _commissionScope;
        public ListasTiposBasicosController(
            IListasTiposBasicosService tiposService,
            ICommissionScopeService commissionScope)
        {
            this._tiposService = tiposService;
            _commissionScope = commissionScope;
        }


        [HttpGet("GetListaPerfiles")]
        public IActionResult GetListaPerfiles()
        {
            var perfiles = this._tiposService.GetAllPerfiles();
            return Ok(perfiles);
        }

        [HttpGet("GetListaTiposIdentificacion")]
        public IActionResult GetListaTiposIdentificacion()
        {
            var tiposIdentificacion = this._tiposService.GetAllTiposIdentificacion();
            return Ok(tiposIdentificacion);
        }
        [HttpGet("GetListaTiposDocMinimo")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListaTiposDocumentosMinimos()
        {
            var tiposIdentificacion = this._tiposService.GetAllTiposDocumentoMinimo();
            return Ok(tiposIdentificacion);
        }

        [HttpGet("GetListaFacultadPerfil")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public IActionResult GetListaFacultadPerfil(int idComision)
        {
            if (!_commissionScope.HasGlobalScope && !_commissionScope.CanAccessCommission(idComision))
            {
                return Forbid();
            }

            var requestedCommissionId = _commissionScope.HasGlobalScope && idComision <= 0
                ? (int?)null
                : idComision;
            var tiposIdentificacion = this._tiposService.GetAllFacultadPerfil(requestedCommissionId);
            return Ok(tiposIdentificacion);
        }

        [HttpGet("GetListaTiposDocumentos")]
        public IActionResult GetListaTiposDocumentos()
        {
            List<TiposBasicosResponseDto> tiposDocumento = new List<TiposBasicosResponseDto>();
            var tiposDocumentoResponse = this._tiposService.GetAllTiposDocumento();
            if (tiposDocumentoResponse != null && tiposDocumentoResponse.Count > 0) {

                tiposDocumentoResponse.ForEach(t =>
                {
                    tiposDocumento.Add(
                        new TiposBasicosResponseDto
                        {
                            codigo = t.codigo,
                            descripcion = t.descripcion,
                            nombre = t.nombre,
                            obligatorio = t.obligatorio,
                            subtipos = t.Subtipos.Select(s => new SubtipoDocumentoDto
                            {
                                codigo = s.codigo,
                                descripcion = s.descripcion,
                                nombre = s.nombre
                            }).ToList()
                        }
                        );
                });
            }

            return Ok(tiposDocumento);
        }
    }
}
