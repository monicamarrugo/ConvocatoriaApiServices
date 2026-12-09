using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
namespace ConvocatoriaApiServices.Controllers;
[ApiController]
[Route("api/notificaciones-correo")]
[Authorize(Roles=RoleNames.Administrador,Policy=AuthorizationPolicyNames.PasswordChanged)]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class MailRecoveryController(IMailRecoveryService service,ApplicationDbContext db):ControllerBase
{
 [HttpGet]
 public Task<MailRecoveryPage> List(string? search,string? type,int page=1,CancellationToken ct=default)=>service.ListAsync(search,type,Math.Clamp(page,1,100000),ct);
 [HttpGet("{id:long}/vista-previa")]
 public Task<MailRecoveryPreview> Preview(long id,CancellationToken ct)=>service.PreviewAsync(id,ct);
 [HttpGet("{id:long}/historial")]
 public async Task<IActionResult> History(long id,CancellationToken ct)=>Ok(await db.Set<CorreoReintentoManual>().AsNoTracking()
  .Where(x=>x.CorreoOrigenId==id).OrderByDescending(x=>x.Id)
  .Select(x=>new {x.Id,x.UsuarioAdminId,x.Estado,x.FechaInicio,x.FechaFin,x.DetalleError,x.CorreoNuevoId}).ToListAsync(ct));
 [HttpPost("{id:long}/reintentar")]
 public async Task<IActionResult> Retry(long id,RetryMailRequest request,CancellationToken ct) {
  if(!request.Confirmar) return BadRequest(new {message="Confirme el destinatario y el contenido antes de enviar."});
  if(!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,out var userId))return Unauthorized();
  var result=await service.RetryAsync(id,userId,ct);
  return result.Succeeded?Ok(result):Conflict(result);
 }
}
public sealed record RetryMailRequest(bool Confirmar);
