using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/resultados-etapa")]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class StageResultsController(
    IStageResultService stageResultService,
    ICommissionScopeService commissionScope) : ControllerBase
{
    [HttpGet("convocatorias/{callCode:int}/aspirantes")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ApplicantReportDto>> GetApplicants(
        int callCode, string? profileCode, int page = 1, CancellationToken cancellationToken = default)
    {
        var commissionId = commissionScope.HasGlobalScope ? null : commissionScope.CurrentCommissionId;
        if (!commissionScope.HasGlobalScope &&
            (!commissionId.HasValue || (!string.IsNullOrWhiteSpace(profileCode) && !commissionScope.CanAccessProfile(profileCode))))
        {
            return Forbid();
        }

        var report = await stageResultService.GetApplicantReportAsync(callCode, profileCode, commissionId, page, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpGet("requisitos-minimos/{registrationCode}")]
    public async Task<IActionResult> GetMinimumRequirements(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(registrationCode))
        {
            return Forbid();
        }

        var evaluation = await stageResultService.GetMinimumRequirementsAsync(registrationCode, cancellationToken);
        return evaluation is null
            ? NotFound(new { message = "No se encontró la inscripción o la etapa de requisitos mínimos." })
            : Ok(evaluation);
    }

    [HttpPost("requisitos-minimos")]
    [RequestFormLimits(MultipartBodyLengthLimit = 15 * 1024 * 1024)]
    public async Task<IActionResult> SaveMinimumRequirements(
        [FromForm] MinimumRequirementsForm form,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(form.RegistrationCode))
        {
            return Forbid();
        }

        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        IReadOnlyCollection<MinimumRequirementValue>? requirements;
        try
        {
            requirements = JsonSerializer.Deserialize<MinimumRequirementValue[]>(
                form.RequirementsJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return BadRequest(new { message = "El detalle de requisitos no tiene un formato válido." });
        }

        if (requirements is null)
        {
            return BadRequest(new { message = "El detalle de requisitos es obligatorio." });
        }

        var command = new SaveMinimumRequirementsCommand(
            form.RegistrationCode,
            form.Decision,
            form.Justification,
            requirements,
            userId);
        var result = await stageResultService.SaveMinimumRequirementsAsync(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("requisitos-minimos/{registrationCode}/acta")]
    [RequestFormLimits(MultipartBodyLengthLimit = 15 * 1024 * 1024)]
    public async Task<IActionResult> UploadMinimumRequirementsAct(
        string registrationCode,
        [FromForm] MinimumRequirementsActForm form,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(registrationCode))
        {
            return Forbid();
        }

        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        if (form.Act is null)
        {
            return BadRequest(new { message = "Debe seleccionar el acta firmada en formato PDF." });
        }

        await using var actStream = form.Act.OpenReadStream();
        var command = new UploadMinimumRequirementsActCommand(
            registrationCode,
            new StageActUpload(
                form.Act.FileName,
                form.Act.ContentType,
                form.Act.Length,
                actStream),
            userId);
        var result = await stageResultService.UploadMinimumRequirementsActAsync(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("requisitos-minimos/{registrationCode}/acta-borrador")]
    public async Task<IActionResult> GenerateMinimumRequirementsActDraft(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(registrationCode))
        {
            return Forbid();
        }

        var file = await stageResultService.GenerateMinimumRequirementsActDraftAsync(
            registrationCode,
            cancellationToken);
        return file is null
            ? NotFound(new { message = "Primero debe guardar el resultado de requisitos mínimos antes de generar el acta." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("requisitos-minimos/{registrationCode}/acta")]
    public async Task<IActionResult> DownloadMinimumRequirementsAct(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(registrationCode))
        {
            return Forbid();
        }

        var file = await stageResultService.GetMinimumRequirementsActAsync(registrationCode, cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró el acta del resultado." })
            : File(file.Content, file.ContentType, file.FileName);
    }
}

public sealed class MinimumRequirementsForm
{
    public string RegistrationCode { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public string RequirementsJson { get; set; } = "[]";
}

public sealed class MinimumRequirementsActForm
{
    public IFormFile? Act { get; set; }
}
