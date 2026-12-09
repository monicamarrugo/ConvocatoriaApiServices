using System.ComponentModel.DataAnnotations;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/resultados-publicos")]
public sealed class PublicResultsController(
    IPublicResultsService publicResultsService,
    IPublicResultsTokenService tokenService,
    IStagePublicationService publicationService,
    IResumeEvaluationService resumeEvaluationService) : ControllerBase
{
    private const string SessionHeader = "X-Results-Session";

    [HttpPost("sesion")]
    [EnableRateLimiting("public-results-session")]
    public async Task<IActionResult> StartSession(
        [FromBody] PublicResultsSessionRequest request,
        CancellationToken cancellationToken)
    {
        var dashboard = await publicResultsService.AuthenticateAsync(
            request.RegistrationCode,
            request.Email,
            cancellationToken);
        if (dashboard is null)
        {
            return Unauthorized(new { message = "No fue posible validar el código de registro y el correo electrónico." });
        }

        var session = tokenService.Create(dashboard.Applicant.RegistrationCode);
        return Ok(new PublicResultsSessionDto(session.Token, session.ExpiresAt, dashboard));
    }

    [HttpGet("consulta")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var registrationCode = GetRegistrationCode();
        if (registrationCode is null)
        {
            return Unauthorized(new { message = "La sesión de consulta no es válida o expiró." });
        }

        var dashboard = await publicResultsService.GetDashboardAsync(registrationCode, cancellationToken);
        return dashboard is null
            ? Unauthorized(new { message = "La sesión de consulta no es válida o expiró." })
            : Ok(dashboard);
    }

    [HttpGet("hoja-vida/reporte")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadResumeReport(CancellationToken cancellationToken)
    {
        var registrationCode = GetRegistrationCode();
        if (registrationCode is null)
        {
            return Unauthorized(new { message = "La sesión de consulta no es válida o expiró." });
        }

        // La inscripción procede exclusivamente de la sesión, nunca de parámetros del cliente.
        var dashboard = await publicResultsService.GetDashboardAsync(registrationCode, cancellationToken);
        var stage = dashboard?.Stages.SingleOrDefault(item => item.StageCode == StageCodes.ResumeEvaluation);
        if (stage is not { Published: true, ResumeScoreBreakdown: not null })
        {
            return NotFound(new { message = "El reporte individual todavía no está disponible." });
        }

        var file = await resumeEvaluationService.GenerateEvaluationPdfAsync(
            registrationCode, cancellationToken, includeSignatures: false, publishedOnly: true);
        return file is null
            ? NotFound(new { message = "El reporte individual todavía no está disponible." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("reclamaciones")]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> CreateClaim(
        [FromForm] PublicClaimRequest request,
        CancellationToken cancellationToken)
    {
        var registrationCode = GetRegistrationCode();
        if (registrationCode is null)
        {
            return Unauthorized(new { message = "La sesión de consulta no es válida o expiró." });
        }

        await using var attachmentStream = request.Attachment?.OpenReadStream();
        var result = await publicResultsService.CreateClaimAsync(
            new CreateClaimCommand(
                registrationCode,
                request.StageId,
                request.Argument,
                request.Attachment is null
                    ? null
                    : new PdfUpload(
                        request.Attachment.FileName,
                        request.Attachment.ContentType,
                        request.Attachment.Length,
                        attachmentStream!)),
            cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("reclamaciones/{claimId:long}/adjunto")]
    public async Task<IActionResult> DownloadClaimAttachment(
        long claimId,
        CancellationToken cancellationToken)
    {
        var registrationCode = GetRegistrationCode();
        if (registrationCode is null)
        {
            return Unauthorized(new { message = "La sesión de consulta no es válida o expiró." });
        }

        var file = await publicResultsService.GetClaimAttachmentAsync(
            registrationCode, claimId, cancellationToken);
        return file is null
            ? NotFound(new { message = "El archivo adjunto no está disponible." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("reclamaciones/{claimId:long}/respuesta")]
    public async Task<IActionResult> DownloadClaimResponse(
        long claimId,
        CancellationToken cancellationToken)
    {
        var registrationCode = GetRegistrationCode();
        if (registrationCode is null)
        {
            return Unauthorized(new { message = "La sesión de consulta no es válida o expiró." });
        }

        var file = await publicResultsService.GetClaimResponseAsync(registrationCode, claimId, cancellationToken);
        return file is null
            ? NotFound(new { message = "La respuesta oficial no está disponible." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("documentos")]
    public async Task<IActionResult> GetPublishedDocuments(CancellationToken cancellationToken) =>
        Ok(await publicationService.GetPublishedDocumentsAsync(cancellationToken));

    [HttpGet("documentos/{documentId:long}")]
    public async Task<IActionResult> DownloadPublishedDocument(
        long documentId,
        CancellationToken cancellationToken)
    {
        var file = await publicationService.GetPublishedDocumentAsync(documentId, cancellationToken);
        return file is null
            ? NotFound(new { message = "El documento de resultados no está disponible." })
            : File(file.Content, file.ContentType, file.FileName);
    }

    private string? GetRegistrationCode()
    {
        var token = Request.Headers[SessionHeader].FirstOrDefault();
        return token is null ? null : tokenService.Validate(token);
    }
}

public sealed class PublicResultsSessionRequest
{
    [Required]
    [StringLength(100, MinimumLength = 4)]
    public string RegistrationCode { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

public sealed class PublicClaimRequest
{
    public long StageId { get; set; }

    [Required]
    [StringLength(5000, MinimumLength = 10)]
    public string Argument { get; set; } = string.Empty;
    public IFormFile? Attachment { get; set; }
}
