using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/competencias-academicas")]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class CompetenciasAcademicasController(
    IAcademicCompetencyService service,
    ICommissionScopeService commissionScope) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] int codigoConvocatoria,
        [FromQuery] string? codigoPerfil,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(codigoPerfil) && !commissionScope.CanAccessProfile(codigoPerfil))
        {
            return Forbid();
        }
        if (!commissionScope.HasGlobalScope && !commissionScope.CurrentCommissionId.HasValue)
        {
            return Forbid();
        }
        var dashboard = await service.GetDashboardAsync(
            codigoConvocatoria,
            codigoPerfil,
            commissionScope.HasGlobalScope ? null : commissionScope.CurrentCommissionId,
            cancellationToken);
        return dashboard is null
            ? NotFound(new { message = "No se encontró la convocatoria, sus etapas o la rúbrica de competencias." })
            : Ok(dashboard);
    }

    [HttpGet("{codigoInscripcion}")]
    public async Task<IActionResult> GetWorkspace(string codigoInscripcion, CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        var workspace = await service.GetWorkspaceAsync(
            codigoInscripcion,
            commissionScope.HasGlobalScope ? null : commissionScope.CurrentCommissionId,
            cancellationToken);
        return workspace is null
            ? NotFound(new { message = "No se encontró el aspirante o no fue admitido en hoja de vida." })
            : Ok(workspace);
    }

    [HttpGet("{codigoInscripcion}/evaluadores/{identificacionEvaluador}")]
    public async Task<IActionResult> GetEvaluation(
        string codigoInscripcion,
        string identificacionEvaluador,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        var evaluation = await service.GetEvaluationAsync(
            codigoInscripcion, identificacionEvaluador, cancellationToken);
        return evaluation is null
            ? NotFound(new { message = "No se encontró una evaluación para ese evaluador." })
            : Ok(evaluation);
    }

    [HttpPut("{codigoInscripcion}/evaluadores/{identificacionEvaluador}")]
    public async Task<IActionResult> SaveEvaluation(
        string codigoInscripcion,
        string identificacionEvaluador,
        [FromBody] SaveAcademicCompetencyRequest request,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }
        var result = await service.SaveEvaluationAsync(
            new SaveAcademicCompetencyEvaluationCommand(
                codigoInscripcion,
                identificacionEvaluador,
                request.EvaluatorName ?? string.Empty,
                request.Observation ?? string.Empty,
                request.Selections ?? [],
                userId),
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{codigoInscripcion}/consolidar")]
    public async Task<IActionResult> Consolidate(string codigoInscripcion, CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }
        var result = await service.ConsolidateAsync(codigoInscripcion, userId, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{codigoInscripcion}/consolidado/pdf")]
    public async Task<IActionResult> GenerateConsolidatedPdf(
        string codigoInscripcion,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        var file = await service.GenerateConsolidatedPdfAsync(codigoInscripcion, cancellationToken);
        return file is null
            ? BadRequest(new { message = "Primero debe consolidar el resultado vigente del aspirante." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("{codigoInscripcion}/consolidado/acta")]
    [RequestFormLimits(MultipartBodyLengthLimit = 15 * 1024 * 1024)]
    public async Task<IActionResult> UploadConsolidatedSignedAct(
        string codigoInscripcion,
        [FromForm] AcademicCompetencyActForm form,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }
        if (form.Act is null)
        {
            return BadRequest(new { message = "Debe seleccionar el acta consolidada firmada en formato PDF." });
        }
        await using var stream = form.Act.OpenReadStream();
        var result = await service.UploadConsolidatedSignedActAsync(
            codigoInscripcion,
            new StageActUpload(form.Act.FileName, form.Act.ContentType, form.Act.Length, stream),
            userId,
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{codigoInscripcion}/consolidado/acta")]
    public async Task<IActionResult> DownloadConsolidatedSignedAct(
        string codigoInscripcion,
        CancellationToken cancellationToken)
    {
        if (!commissionScope.CanAccessRegistration(codigoInscripcion))
        {
            return Forbid();
        }
        var file = await service.GetConsolidatedSignedActAsync(codigoInscripcion, cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró el acta consolidada firmada." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out userId);
}

public sealed record SaveAcademicCompetencyRequest(
    string? EvaluatorName,
    string? Observation,
    IReadOnlyCollection<AcademicCompetencySelectionValue>? Selections);

public sealed class AcademicCompetencyActForm
{
    public IFormFile? Act { get; set; }
}
