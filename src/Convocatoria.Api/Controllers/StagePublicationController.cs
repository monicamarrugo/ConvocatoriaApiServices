using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/publicacion-etapas")]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class StagePublicationController(IStagePublicationService publicationService) : ControllerBase
{
    [HttpGet("convocatorias")]
    public async Task<IActionResult> GetCalls(CancellationToken cancellationToken) =>
        Ok(await publicationService.GetCallsAsync(cancellationToken));

    [HttpGet("convocatorias/{callCode:int}")]
    public async Task<IActionResult> GetStages(int callCode, CancellationToken cancellationToken) =>
        Ok(await publicationService.GetStagesAsync(callCode, cancellationToken));

    [HttpPut("etapas/{stageId:long}")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> UpdateStage(
        long stageId,
        [FromForm] UpdateStagePublicationForm form,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        await using var documentStream = form.ConsolidatedDocument?.OpenReadStream();
        var command = new UpdateStagePublicationCommand(
            stageId,
            form.ResultsPublished,
            form.ClaimsEnabled,
            form.ClaimsStartAt,
            form.ClaimsEndAt,
            form.ConsolidatedDocument is null
                ? null
                : new PdfUpload(
                    form.ConsolidatedDocument.FileName,
                    form.ConsolidatedDocument.ContentType,
                    form.ConsolidatedDocument.Length,
                    documentStream!),
            userId);
        var result = await publicationService.UpdateStageAsync(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("etapas/{stageId:long}/despues-reclamaciones")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> UpdateAfterClaims(long stageId,
        [FromForm] AfterClaimsPublicationForm form, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        await using var stream = form.Document?.OpenReadStream();
        var result = await publicationService.UpdateAfterClaimsAsync(stageId, form.Published,
            form.Document is null ? null : new PdfUpload(form.Document.FileName, form.Document.ContentType,
                form.Document.Length, stream!), userId, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("etapas/{stageId:long}/reclamaciones")]
    public async Task<IActionResult> GetClaims(
        long stageId,
        [FromQuery] string? profileCode,
        CancellationToken cancellationToken) =>
        Ok(await publicationService.GetClaimsAsync(stageId, profileCode, cancellationToken));

    [HttpGet("reclamaciones/{claimId:long}/adjunto")]
    public async Task<IActionResult> DownloadClaimAttachment(
        long claimId,
        CancellationToken cancellationToken)
    {
        var file = await publicationService.GetClaimAttachmentAsync(claimId, cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró el archivo adjunto de la reclamación." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("reclamaciones/{claimId:long}/respuesta")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.Evaluador)]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> UploadClaimResponse(
        long claimId,
        [FromForm] ClaimResponseForm form,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }
        if (form.Response is null)
        {
            return BadRequest(new { message = "Debe seleccionar el PDF de respuesta oficial." });
        }

        await using var stream = form.Response.OpenReadStream();
        var result = await publicationService.UploadClaimResponseAsync(
            claimId,
            new PdfUpload(form.Response.FileName, form.Response.ContentType, form.Response.Length, stream),
            form.ResponseOutcome,
            form.ResponseObservation,
            userId,
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reclamaciones/{claimId:long}/autorizar-rectificacion")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral)]
    public async Task<IActionResult> AuthorizeResultCorrection(
        long claimId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        var result = await publicationService.AuthorizeResultCorrectionAsync(
            claimId,
            userId,
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reclamaciones/{claimId:long}/decision-respuesta")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.Evaluador)]
    public async Task<IActionResult> SetClaimResponseDecision(
        long claimId,
        [FromBody] ClaimResponseDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }
        var result = await publicationService.SetClaimResponseDecisionAsync(
            claimId,
            request.ResponseOutcome,
            request.ResponseObservation,
            userId,
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("reclamaciones/{claimId:long}/evaluacion")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.Evaluador)]
    public async Task<IActionResult> GetCorrectionEvaluation(long claimId, CancellationToken cancellationToken)
    {
        var evaluation = await publicationService.GetCorrectionEvaluationAsync(claimId, cancellationToken);
        return evaluation is null ? NotFound(new { message = "No hay una rectificación autorizada disponible." }) : Ok(evaluation);
    }

    [HttpPost("reclamaciones/{claimId:long}/rectificar-resultado")]
    [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.Evaluador)]
    public async Task<IActionResult> CorrectClaimResult(
        long claimId,
        [FromBody] CorrectClaimResultRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un identificador de usuario válido." });
        }

        var result = await publicationService.CorrectClaimResultAsync(
            new CorrectClaimResultCommand(
                claimId,
                request.Decision,
                request.Score,
                request.Observation,
                userId, request.Evaluation),
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("reclamaciones/{claimId:long}/respuesta")]
    public async Task<IActionResult> DownloadClaimResponse(
        long claimId,
        CancellationToken cancellationToken)
    {
        var file = await publicationService.GetClaimResponseAsync(claimId, cancellationToken);
        return file is null
            ? NotFound(new { message = "No se encontró la respuesta oficial de la reclamación." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out userId);
}

public sealed class UpdateStagePublicationForm
{
    public bool ResultsPublished { get; set; }
    public bool ClaimsEnabled { get; set; }
    public DateTimeOffset? ClaimsStartAt { get; set; }
    public DateTimeOffset? ClaimsEndAt { get; set; }
    public IFormFile? ConsolidatedDocument { get; set; }
}

public sealed class ClaimResponseForm
{
    public IFormFile? Response { get; set; }
    public string ResponseOutcome { get; set; } = string.Empty;
    public string ResponseObservation { get; set; } = string.Empty;
}

public sealed record CorrectClaimResultRequest(
    string Decision,
    decimal? Score,
    string Observation,
    CorrectionEvaluationValues? Evaluation = null);

public sealed record ClaimResponseDecisionRequest(
    string ResponseOutcome,
    string ResponseObservation);

public sealed class AfterClaimsPublicationForm
{
    public bool Published { get; set; }
    public IFormFile? Document { get; set; }
}
