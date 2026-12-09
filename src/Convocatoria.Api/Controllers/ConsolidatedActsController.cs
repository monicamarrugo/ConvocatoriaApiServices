using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/actas-consolidadas")]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class ConsolidatedActsController(IConsolidatedActService service) : ControllerBase
{
    [HttpGet("convocatorias")]
    public async Task<IActionResult> GetCalls(CancellationToken cancellationToken) =>
        Ok(await service.GetCallsAsync(cancellationToken));

    [HttpGet("convocatorias/{callCode:int}")]
    public async Task<IActionResult> GetDashboard(int callCode, CancellationToken cancellationToken)
    {
        var dashboard = await service.GetDashboardAsync(callCode, cancellationToken);
        return dashboard is null
            ? NotFound(new { message = "No se encontró la convocatoria indicada." })
            : Ok(dashboard);
    }

    [HttpGet("actas-individuales/{actId:long}")]
    public async Task<IActionResult> DownloadIndividualAct(long actId, CancellationToken cancellationToken)
    {
        var file = await service.GetIndividualActAsync(actId, cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró el acta firmada de la comisión de unidad." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("informes-psicologicos/{registrationCode}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadPsychologicalReport(string registrationCode,
        [FromServices] ICommissionScopeService scope,
        [FromServices] IPsychologicalTestService psychologicalService,
        CancellationToken cancellationToken)
    {
        var code = registrationCode.Trim().ToUpperInvariant();
        if (!scope.CanAccessRegistration(code)) return Forbid();
        var file = await psychologicalService.GetIndividualReportAsync(code, cancellationToken);
        return file is null ? NotFound(new { message = "No se encontró el informe psicológico." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("etapas/{stageId:long}/generar")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    public async Task<IActionResult> Generate(long stageId, CancellationToken cancellationToken, [FromQuery] bool definitive = false)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        var file = await service.GenerateAsync(stageId, userId, cancellationToken, definitive);
        return file is null
            ? BadRequest(new { message = "No hay resultados disponibles, la etapa no tiene formato o existen evaluaciones/reclamaciones pendientes para el acta definitiva." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("etapas/{stageId:long}/firmada")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    [RequestFormLimits(MultipartBodyLengthLimit = 110 * 1024 * 1024)]
    public async Task<IActionResult> UploadSigned(
        long stageId,
        [FromForm] ConsolidatedActUploadForm form,
        CancellationToken cancellationToken, [FromQuery] bool definitive = false)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }
        if (form.Document is null)
        {
            return BadRequest(new { message = "Debe seleccionar el acta consolidada firmada en PDF." });
        }

        await using var stream = form.Document.OpenReadStream();
        var result = await service.UploadSignedAsync(
            stageId,
            new PdfUpload(form.Document.FileName, form.Document.ContentType, form.Document.Length, stream),
            userId,
            cancellationToken, definitive);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("etapas/{stageId:long}/firmada")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    public async Task<IActionResult> DownloadSigned(long stageId, CancellationToken cancellationToken, [FromQuery] bool definitive = false)
    {
        var file = await service.GetSignedAsync(stageId, cancellationToken, definitive);
        return file is null
            ? NotFound(new { message = "La etapa no tiene un acta consolidada firmada." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out userId);
}

public sealed class ConsolidatedActUploadForm
{
    public IFormFile? Document { get; set; }
}
