using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/hoja-vida")]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class HojaVidaController(
    IResumeEvaluationService resumeEvaluationService,
    ICommissionScopeService commissionScope) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] int codigoConvocatoria,
        [FromQuery] string? codigoPerfil,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(codigoPerfil)
            && !commissionScope.CanAccessProfile(codigoPerfil))
        {
            return Forbid();
        }

        if (!commissionScope.HasGlobalScope && !commissionScope.CurrentCommissionId.HasValue)
        {
            return Forbid();
        }

        var dashboard = await resumeEvaluationService.GetDashboardAsync(
            codigoConvocatoria,
            codigoPerfil,
            commissionScope.HasGlobalScope ? null : commissionScope.CurrentCommissionId,
            cancellationToken);
        return dashboard is null
            ? NotFound(new
            {
                message = "No se encontró la convocatoria, sus etapas o la rúbrica de hoja de vida."
            })
            : Ok(dashboard);
    }

    [HttpGet("{codigoInscripcion}")]
    public async Task<IActionResult> GetEvaluation(
        string codigoInscripcion,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }

        var evaluation = await resumeEvaluationService.GetEvaluationAsync(
            codigoInscripcion,
            cancellationToken);
        return evaluation is null
            ? NotFound(new
            {
                message = "No se encontró el aspirante o no fue admitido en la prueba psicológica."
            })
            : Ok(evaluation);
    }

    [HttpPut("{codigoInscripcion}")]
    public async Task<IActionResult> SaveEvaluation(
        string codigoInscripcion,
        [FromBody] SaveResumeEvaluationRequest request,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }

        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }

        var command = new SaveResumeEvaluationCommand(
            request.CallCode,
            codigoInscripcion,
            request.Selections ?? [],
            request.GeneralObservation ?? string.Empty,
            userId);
        var result = await resumeEvaluationService.SaveEvaluationAsync(
            command,
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{codigoInscripcion}/pdf")]
    public async Task<IActionResult> DownloadEvaluationPdf(
        string codigoInscripcion,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }

        var file = await resumeEvaluationService.GenerateEvaluationPdfAsync(
            codigoInscripcion,
            cancellationToken);
        return file is null
            ? NotFound(new { message = "La evaluación todavía no ha sido guardada." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("{codigoInscripcion}/acta")]
    [RequestFormLimits(MultipartBodyLengthLimit = 15 * 1024 * 1024)]
    public async Task<IActionResult> UploadSignedAct(
        string codigoInscripcion,
        [FromForm] ResumeEvaluationActForm form,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }

        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }

        if (form.Act is null)
        {
            return BadRequest(new { message = "Debe seleccionar el acta firmada en formato PDF." });
        }

        await using var actStream = form.Act.OpenReadStream();
        var command = new UploadResumeEvaluationActCommand(
            codigoInscripcion,
            new StageActUpload(
                form.Act.FileName,
                form.Act.ContentType,
                form.Act.Length,
                actStream),
            userId);
        var result = await resumeEvaluationService.UploadSignedActAsync(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{codigoInscripcion}/acta")]
    public async Task<IActionResult> DownloadSignedAct(
        string codigoInscripcion,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }

        var file = await resumeEvaluationService.GetSignedActAsync(
            codigoInscripcion,
            cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró el acta firmada de la evaluación." })
            : File(file.Content, file.ContentType, file.FileName);
    }
}

public sealed record SaveResumeEvaluationRequest(
    int CallCode,
    IReadOnlyCollection<ResumeSelectionValue>? Selections,
    string? GeneralObservation);

public sealed class ResumeEvaluationActForm
{
    public IFormFile? Act { get; set; }
}
