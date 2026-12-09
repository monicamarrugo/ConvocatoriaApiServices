using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConvocatoriaApiServices.Controllers;

[ApiController]
[Route("api/avisos")]
[Authorize(Roles = RoleNames.ComiteCentral + "," + RoleNames.Administrador, Policy = AuthorizationPolicyNames.PasswordChanged)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AvisosController(IAvisoService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> PublicList(CancellationToken cancellationToken) => Ok(await service.ListAsync(false, cancellationToken));

    [HttpGet("gestion")]
    public async Task<IActionResult> ManagementList(CancellationToken cancellationToken) => Ok(await service.ListAsync(true, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(AvisoForm form, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)) return Unauthorized();
        var item = await service.CreateAsync(form.Titulo, form.Descripcion, form.Activo, userId, cancellationToken);
        return Ok(item);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, AvisoForm form, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)) return Unauthorized();
        return await service.UpdateAsync(id, form.Titulo, form.Descripcion, form.Activo, userId, cancellationToken)
            ? Ok(new { message = "Aviso guardado." }) : NotFound(new { message = "No se encontró el aviso." });
    }

    [HttpPatch("{id:long}/estado")]
    public async Task<IActionResult> SetActive(long id, AvisoEstadoForm form, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)) return Unauthorized();
        return await service.SetActiveAsync(id, form.Activo, userId, cancellationToken)
            ? Ok(new { message = "Estado actualizado." }) : NotFound(new { message = "No se encontró el aviso." });
    }

    [HttpPost("con-archivo")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public Task<IActionResult> CreateWithAttachment([FromForm] AvisoAttachmentForm form, CancellationToken cancellationToken) =>
        SaveWithAttachment(null, form, cancellationToken);

    [HttpPut("{id:long}/con-archivo")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public Task<IActionResult> UpdateWithAttachment(long id, [FromForm] AvisoAttachmentForm form, CancellationToken cancellationToken) =>
        SaveWithAttachment(id, form, cancellationToken);

    private async Task<IActionResult> SaveWithAttachment(long? id, AvisoAttachmentForm form, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)) return Unauthorized();
        AvisoAttachment? attachment = null;
        if (form.Archivo is not null)
        {
            if (form.Archivo.Length <= 0 || form.Archivo.Length > 10 * 1024 * 1024)
                return BadRequest(new { message = "El archivo no debe estar vacío ni superar 10 MB." });
            using var buffer = new MemoryStream();
            await form.Archivo.CopyToAsync(buffer, cancellationToken);
            attachment = new(form.Archivo.FileName, buffer.ToArray());
        }
        try
        {
            if (id is null) return Ok(await service.CreateAsync(form.Titulo, form.Descripcion, form.Activo, userId, cancellationToken, attachment));
            return await service.UpdateAsync(id.Value, form.Titulo, form.Descripcion, form.Activo, userId, cancellationToken, attachment, form.QuitarArchivo)
                ? Ok(new { message = "Aviso guardado." }) : NotFound(new { message = "No se encontró el aviso." });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpGet("{id:long}/archivo")]
    public Task<IActionResult> PublicAttachment(long id, CancellationToken cancellationToken) => DownloadAttachment(id, false, cancellationToken);

    [HttpGet("gestion/{id:long}/archivo")]
    public Task<IActionResult> ManagementAttachment(long id, CancellationToken cancellationToken) => DownloadAttachment(id, true, cancellationToken);

    private async Task<IActionResult> DownloadAttachment(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var attachment = await service.GetAttachmentAsync(id, includeInactive, cancellationToken);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return attachment is null ? NotFound() : File(attachment.Content, "application/octet-stream", attachment.FileName);
    }
}

public class AvisoForm
{
    [Required, StringLength(200)] public string Titulo { get; set; } = string.Empty;
    [Required, StringLength(10000)] public string Descripcion { get; set; } = string.Empty;
    public bool Activo { get; set; }
}
public sealed record AvisoEstadoForm(bool Activo);
public sealed class AvisoAttachmentForm : AvisoForm
{
    public IFormFile? Archivo { get; set; }
    public bool QuitarArchivo { get; set; }
}
