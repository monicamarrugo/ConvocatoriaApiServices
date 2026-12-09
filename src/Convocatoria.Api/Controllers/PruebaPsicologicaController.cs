using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/prueba-psicologica")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(
    Roles = RoleNames.Administrador + "," + RoleNames.Psicologia,
    Policy = AuthorizationPolicyNames.PasswordChanged)]
public sealed class PruebaPsicologicaController(
    IPsychologicalTestService psychologicalTestService) : ControllerBase
{
    [HttpPost("aspirantes/{registrationCode}/informe")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public async Task<IActionResult> UploadIndividualReport(string registrationCode, [FromForm] PsychologicalReportForm form, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)) return Unauthorized();
        if (form.Document is null) return BadRequest(new { message = "Seleccione el informe en PDF." });
        await using var stream = form.Document.OpenReadStream();
        var result = await psychologicalTestService.UploadIndividualReportAsync(registrationCode,
            new PdfUpload(form.Document.FileName, form.Document.ContentType, form.Document.Length, stream), userId, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("aspirantes/{registrationCode}/informe")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadIndividualReport(string registrationCode, CancellationToken cancellationToken)
    {
        var report = await psychologicalTestService.GetIndividualReportAsync(registrationCode, cancellationToken);
        return report is null ? NotFound(new { message = "No se encontró el informe psicológico." })
            : File(report.Content, report.ContentType, report.FileName);
    }
    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] int codigoConvocatoria,
        [FromQuery] string? codigoPerfil,
        CancellationToken cancellationToken)
    {
        var dashboard = await psychologicalTestService.GetDashboardAsync(
            codigoConvocatoria,
            codigoPerfil,
            cancellationToken);
        return dashboard is null
            ? NotFound(new { message = "No se encontró la convocatoria o la etapa psicológica." })
            : Ok(dashboard);
    }

    [HttpPost("resultados")]
    public async Task<IActionResult> SaveResults(
        [FromBody] SavePsychologicalResultsRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return Unauthorized(new { message = "El token no contiene un usuario válido." });
        }

        var command = new SavePsychologicalResultsCommand(
            request.CallCode,
            request.Results,
            userId);
        var result = await psychologicalTestService.SaveResultsAsync(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("reporte")]
    public async Task<IActionResult> DownloadReport(
        [FromQuery] int codigoConvocatoria,
        [FromQuery] string? codigoPerfil,
        CancellationToken cancellationToken)
    {
        var file = await psychologicalTestService.GenerateReportAsync(
            codigoConvocatoria,
            codigoPerfil,
            cancellationToken);
        return file is null
            ? NotFound(new { message = "No hay aspirantes para generar el reporte solicitado." })
            : File(file.Content, file.ContentType, file.FileName);
    }
}

public sealed record SavePsychologicalResultsRequest(
    int CallCode,
    IReadOnlyCollection<PsychologicalResultValue> Results);

public sealed class PsychologicalReportForm
{
    public IFormFile? Document { get; set; }
}
