using System.Net.Mail;
using System.Reflection;
using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Entities;
using Convocatoria.Infrastructure.Email;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;
using ConvocatoriaApiServices.Controllers;
using Npgsql;
var cs=Environment.GetEnvironmentVariable("MAIL_QA_CONNECTION")!;
var parsed=new NpgsqlConnectionStringBuilder(cs);
if(parsed.Host!="localhost"||!parsed.Database!.StartsWith("udc_mail_recovery_qa_"))throw new Exception("Solo QA aislada");
var dbOptions=new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(cs).Options;
ApplicationDbContext Open()=>new(dbOptions);
await using var db=Open();
var reg=await db.Inscripcion_Convocatorias.Include(x=>x.Participante).FirstAsync(x=>db.Documentos.Any(d=>d.codigo_inscripcion==x.codigo));
var admin=await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM usuario LIMIT 1").SingleAsync();
// Solo en copia QA: eliminar auditoría previa de este fixture para aislar equivalencias.
await db.CorreosEnvio.Where(x=>x.CodigoInscripcion==reg.codigo).ExecuteDeleteAsync();
reg.finalizada=false;await db.SaveChangesAsync();
var fake=new FakeSender();
IMailRecoveryService Service(ApplicationDbContext c,IEmailSender f,bool enabled=true)=>(IMailRecoveryService)Activator.CreateInstance(Assembly.Load("Convocatoria.Infrastructure").GetType("Convocatoria.Infrastructure.Email.MailRecoveryService")!,c,f,Options.Create(new SmtpOptions{Enabled=enabled}))!;
var service=Service(db,fake);
void Check(bool pass,string text){if(!pass)throw new Exception(text);}
async Task<long> Source(string type,string? email=null){var row=new CorreoEnvio{CodigoInscripcion=reg.codigo,Destinatario=email??reg.Participante.email,TipoCorreo=type,Asunto="Prueba",Estado="FALLIDO",FechaIntento=DateTimeOffset.UtcNow,DetalleError="5.4.5 Daily user sending limit exceeded"};db.CorreosEnvio.Add(row);await db.SaveChangesAsync();return row.Id;}
var registration=await Source("REGISTRO_INSCRIPCION");
var final=await Source("FINALIZACION_INSCRIPCION");
var session=await Source("CIERRE_SESION_DOCUMENTOS");
var mismatch=await Source("REGISTRO_INSCRIPCION","different@example.invalid");
Check(!(await service.PreviewAsync(session,default)).CanRetry,"Session history should block");
Check(!(await service.PreviewAsync(final,default)).CanRetry,"Unfinalized should block");
Check(!(await service.PreviewAsync(mismatch,default)).CanRetry,"Changed address should block");
Check(!(await Service(db,fake,false).RetryAsync(registration,admin,default)).Succeeded && fake.Count==0,"Disabled SMTP false success");
Check((await service.ListAsync(reg.codigo,null,1,default)).Items.Count==4,"List query failed");
 var unknown=await Source("REGISTRO_INSCRIPCION");
 var unknownRow=await db.CorreosEnvio.SingleAsync(x=>x.Id==unknown);unknownRow.DetalleError="Timeout";await db.SaveChangesAsync();
 Check(!(await service.PreviewAsync(unknown,default)).CanRetry,"Historical uncertain failure should block");
 var sent=new CorreoEnvio{CodigoInscripcion=reg.codigo,Destinatario=reg.Participante.email,TipoCorreo="REGISTRO_INSCRIPCION",Asunto="Prueba",Estado="ENVIADO",FechaIntento=DateTimeOffset.UtcNow};
 db.CorreosEnvio.Add(sent);await db.SaveChangesAsync();
 Check(!(await service.PreviewAsync(registration,default)).CanRetry,"Historical success should block");
 db.CorreosEnvio.Remove(sent);await db.SaveChangesAsync();
Check((await service.PreviewAsync(registration,default)).TextBody!.Contains(reg.codigo),"Original code missing");
fake.Error=new SmtpException(SmtpStatusCode.MailboxUnavailable,"5.4.5 Daily user sending limit exceeded");
var fail=await service.RetryAsync(registration,admin,default);
Check(fail.Status=="FALLIDO" && fake.Count==1,"Explicit rejection should be recorded");
fake.Error=null;
Check((await service.RetryAsync(registration,admin,default)).Succeeded,"Retry after rejection failed");
var duplicate=await Source("REGISTRO_INSCRIPCION");
Check(!(await service.RetryAsync(duplicate,admin,default)).Succeeded && fake.Count==2,"Equivalent duplicate sent");
reg.finalizada=true;await db.SaveChangesAsync();
async Task<string> Fingerprint(){var parts=new List<string>();foreach(var table in new[]{"inscripcion_convocatoria","participante","documento","resultado_etapa","reclamacion","evaluacion_hoja_vida","evaluacion_competencia","inscripcion_documentomin"}){
 parts.Add(await db.Database.SqlQueryRaw<string>($"SELECT md5(coalesce(string_agg(to_jsonb(t)::text,'' ORDER BY to_jsonb(t)::text),'')) AS \"Value\" FROM public.{table} t").SingleAsync());}return string.Join("|",parts);}
var before=await Fingerprint();
var gate=new FakeSender{Wait=true};await using var db1=Open();await using var db2=Open();
var first=Service(db1,gate).RetryAsync(final,admin,default);
await gate.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
var second=await Service(db2,fake).RetryAsync(final,admin,default);
Check(!second.Succeeded,"Concurrent resend allowed");gate.Release.SetResult();Check((await first).Succeeded && gate.Count==1,"First concurrent attempt failed");
Check(gate.Last!.Type=="FINALIZACION_INSCRIPCION" && gate.Last.To==reg.Participante.email,"Wrong message reconstructed");
Check(await Fingerprint()==before,"Business data modified by mail retry");
// Probar bloqueo persistente por resultado incierto usando otro fixture de destinatario válido.
await db.CorreosReintentoManual.Where(x=>x.CorreoOrigenId==registration).ExecuteDeleteAsync();
fake.Error=new IOException("Connection lost after submit");
Check((await service.RetryAsync(registration,admin,default)).Status=="REVISION","Uncertain result should require review");
var count=fake.Count;Check(!(await service.RetryAsync(registration,admin,default)).Succeeded && fake.Count==count,"Uncertain resend allowed");
var auth=typeof(MailRecoveryController).GetCustomAttribute<AuthorizeAttribute>()!;
Check(auth.Roles=="ADMINISTRADOR" && !string.IsNullOrEmpty(auth.Policy),"Admin guard missing");
Console.WriteLine("OK: filtros, plantillas, destinatario, finalización, SMTP deshabilitado, rechazo, duplicados, concurrencia, incertidumbre, autorización y datos de negocio intactos. Ningún correo real enviado.");
class FakeSender:IEmailSender {
 public int Count;public Exception? Error;public bool Wait;public EmailMessage? Last;
 public TaskCompletionSource Started=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public TaskCompletionSource Release=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public async Task SendAsync(EmailMessage message,CancellationToken ct=default){Interlocked.Increment(ref Count);Last=message;Started.TrySetResult();if(Wait)await Release.Task.WaitAsync(ct);if(Error!=null)throw Error;}
}
