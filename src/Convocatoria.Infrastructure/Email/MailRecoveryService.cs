using System.Net.Mail;
using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
namespace Convocatoria.Infrastructure.Email;

internal sealed class MailRecoveryService(ApplicationDbContext db, IEmailSender sender, IOptions<SmtpOptions> options) : IMailRecoveryService
{
 private IQueryable<CorreoReintentoManual> Attempts => db.Set<CorreoReintentoManual>();
 public async Task<MailRecoveryPage> ListAsync(string? search,string? type,int page,CancellationToken ct)
 {
  page=Math.Max(1,page);
  var q=db.CorreosEnvio.AsNoTracking().Where(x=>x.Estado=="FALLIDO" && !Attempts.Any(a=>a.CorreoNuevoId==x.Id));
  if(!string.IsNullOrWhiteSpace(search)) { var term=search.Trim();q=q.Where(x=>x.CodigoInscripcion.Contains(term)||x.Destinatario.Contains(term)); }
  if(!string.IsNullOrWhiteSpace(type)) q=q.Where(x=>x.TipoCorreo==type);
  var total=await q.CountAsync(ct);
  var items=await q.OrderByDescending(x=>x.FechaIntento).ThenByDescending(x=>x.Id).Skip((page-1)*25).Take(25)
   .Select(x=>new MailRecoveryRow(x.Id,x.CodigoInscripcion,x.TipoCorreo,x.Destinatario,x.Asunto,x.FechaIntento,x.Estado,x.DetalleError,
    Attempts.Where(a=>a.CorreoOrigenId==x.Id).OrderByDescending(a=>a.Id).Select(a=>a.Estado).FirstOrDefault())).ToListAsync(ct);
  return new(items,total,page);
 }
 private async Task<string?> BlockedAsync(CorreoEnvio source,CancellationToken ct)
 {
  if(!options.Value.Enabled) return "El envío SMTP está deshabilitado.";
  if(source.Estado!="FALLIDO") return "Solo se pueden recuperar mensajes fallidos.";
  if(source.DetalleError?.Contains("5.4.5",StringComparison.OrdinalIgnoreCase)!=true
    && source.DetalleError?.Contains("Daily user sending limit exceeded",StringComparison.OrdinalIgnoreCase)!=true)
   return "Este error requiere revisión manual. La recuperación inicial está habilitada para los rechazos por límite diario de Google (5.4.5).";
  if(source.TipoCorreo is not ("REGISTRO_INSCRIPCION" or "FINALIZACION_INSCRIPCION"))
   return "Este tipo requiere revisión manual: no se conserva el detalle histórico de la sesión de carga.";
  var equivalent=db.CorreosEnvio.Where(x=>x.CodigoInscripcion==source.CodigoInscripcion && x.TipoCorreo==source.TipoCorreo && x.Destinatario.ToUpper()==source.Destinatario.ToUpper());
  if(await equivalent.AnyAsync(x=>x.Estado=="ENVIADO",ct)) return "Ya existe un envío exitoso equivalente. No se reenviará.";
  if(await Attempts.AnyAsync(a=>equivalent.Any(x=>x.Id==a.CorreoOrigenId) && (a.Estado=="ENVIADO"||a.Estado=="EN_PROCESO"||a.Estado=="REVISION"),ct))
   return "Existe un reenvío exitoso, en proceso o pendiente de revisión. Consulte su historial antes de repetirlo.";
  return null;
 }
 private async Task<(EmailMessage? Message,string? Error)> BuildAsync(CorreoEnvio source,CancellationToken ct)
 {
  var reg=await db.Inscripcion_Convocatorias.AsNoTracking().Include(x=>x.Participante).Include(x=>x.Convocatoria)
   .SingleOrDefaultAsync(x=>x.codigo==source.CodigoInscripcion,ct);
  if(reg?.Participante is null || reg.Convocatoria is null) return (null,"No se encontró la inscripción y sus datos. No se enviará ningún correo.");
  if(!string.Equals(reg.Participante.email?.Trim(),source.Destinatario.Trim(),StringComparison.OrdinalIgnoreCase))
   return (null,"El destinatario histórico difiere del correo actual. Requiere revisión manual.");
  var capture=new CaptureSender();var templates=new ApplicantNotificationService(capture);
  var name=$"{reg.Participante.nombres} {reg.Participante.apellidos}".Trim();
  if(source.TipoCorreo=="REGISTRO_INSCRIPCION")
   await templates.RegistrationCreatedAsync(source.Destinatario,name,reg.codigo,reg.Convocatoria.nombre,reg.Convocatoria.fecha_inicio.Year,ct);
  else if(source.TipoCorreo=="FINALIZACION_INSCRIPCION") {
   if(!reg.finalizada) return (null,"La inscripción no está finalizada. No se enviará una confirmación incorrecta.");
   var docs=await db.Documentos.AsNoTracking().Include(x=>x.TipoDocumento).ThenInclude(x=>x.Subtipos).Where(x=>x.codigo_inscripcion==reg.codigo).ToListAsync(ct);
   if(docs.Count==0) return (null,"La inscripción finalizada no tiene documentos registrados. Requiere revisión manual.");
   var names=docs.Select(x=> { var type=x.TipoDocumento?.nombre??x.tipo_documento;var sub=x.TipoDocumento?.Subtipos?.FirstOrDefault(s=>s.codigo==x.subtipo_documento)?.nombre;
    return string.IsNullOrWhiteSpace(sub)?type:$"{type} - {sub}"; }).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
   await templates.RegistrationFinalizedAsync(source.Destinatario,name,reg.codigo,reg.Convocatoria.nombre,reg.Convocatoria.fecha_inicio.Year,names,ct);
  } else return (null,"Tipo de correo no admitido para reconstrucción.");
  return (capture.Message,null);
 }
 public async Task<MailRecoveryPreview> PreviewAsync(long id,CancellationToken ct)
 {
  var source=await db.CorreosEnvio.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
  if(source is null) return new(id,null,null,null,false,"No se encontró el correo.");
  var reason=await BlockedAsync(source,ct);
  if(reason is not null) return new(id,source.Destinatario,source.Asunto,null,false,reason);
  var built=await BuildAsync(source,ct);
  return new(id,source.Destinatario,built.Message?.Subject,built.Message?.TextBody,built.Message is not null,built.Error);
 }
 public async Task<MailRecoveryResult> RetryAsync(long id,Guid adminId,CancellationToken ct)
 {
  CorreoReintentoManual attempt;EmailMessage message;
  await using(var tx=await db.Database.BeginTransactionAsync(ct)) {
   var source=await db.CorreosEnvio.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
   if(source is null) return new(false,"No se encontró el correo.","BLOQUEADO");
   // Serializa incluso IDs fallidos distintos del mismo evento, entre procesos de IIS.
   var key=$"mail-recovery:{source.CodigoInscripcion}:{source.TipoCorreo}:{source.Destinatario.ToUpperInvariant()}";
   await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key},0))",ct);
   var reason=await BlockedAsync(source,ct);
   if(reason is not null) return new(false,reason,"BLOQUEADO");
   var built=await BuildAsync(source,ct);
   if(built.Message is null) return new(false,built.Error!,"BLOQUEADO");
   message=built.Message;
   attempt=new(){CorreoOrigenId=id,UsuarioAdminId=adminId,FechaInicio=DateTimeOffset.UtcNow,Asunto=message.Subject,CuerpoHtml=message.HtmlBody,CuerpoTexto=message.TextBody};
   db.Set<CorreoReintentoManual>().Add(attempt);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
  }
  // La reserva persiste antes de SMTP. Una caída deja EN_PROCESO para revisión, nunca se reenvía a ciegas.
  var existingAudits=db.ChangeTracker.Entries<CorreoEnvio>().Select(x=>x.Entity).ToHashSet();
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(45));
  try {
   await sender.SendAsync(message,timeout.Token);
   attempt.Estado="ENVIADO";
  } catch(Exception ex) {
   // Un rechazo SMTP explícito no fue aceptado. Errores de transporte/timeouts son ambiguos.
   attempt.Estado=ex is SmtpException smtp && smtp.StatusCode!=SmtpStatusCode.GeneralFailure ? "FALLIDO" : "REVISION";
   attempt.DetalleError=ex.Message.Length>2000?ex.Message[..2000]:ex.Message;
  }
  attempt.CorreoNuevoId=db.ChangeTracker.Entries<CorreoEnvio>().Select(x=>x.Entity).Where(x=>!existingAudits.Contains(x)&&x.Id>0).Select(x=>(long?)x.Id).LastOrDefault();
  attempt.FechaFin=DateTimeOffset.UtcNow;
  await db.SaveChangesAsync(CancellationToken.None);
  return attempt.Estado=="ENVIADO" ? new(true,"El servidor SMTP aceptó el reenvío.",attempt.Estado)
   : new(false,attempt.Estado=="REVISION"?"No se pudo confirmar el envío. Revise SMTP antes de volver a intentar.":"SMTP rechazó el envío. Revise el error en el historial; no se harán reintentos automáticos.",attempt.Estado);
 }
 private sealed class CaptureSender:IEmailSender {
  public EmailMessage? Message {get;private set;}
  public Task SendAsync(EmailMessage message,CancellationToken ct=default){Message=message;return Task.CompletedTask;}
 }
}
