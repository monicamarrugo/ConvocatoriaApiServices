using System.Reflection;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
var connection=Environment.GetEnvironmentVariable("PUBLICATION_QA_CONNECTION")!;
var parsed=new NpgsqlConnectionStringBuilder(connection);
if(parsed.Host!="localhost" || !parsed.Database!.StartsWith("udc_publication_qa_")) throw new Exception("Only local QA clone allowed");
await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
await using var tx=await db.Database.BeginTransactionAsync();
var asm=Assembly.Load("Convocatoria.Infrastructure");
var options=Options.Create(new StageDocumentOptions());
var pub=(IPublicResultsService)Activator.CreateInstance(asm.GetType("Convocatoria.Infrastructure.StageResults.PublicResultsService")!,db,options)!;
var resume=(IResumeEvaluationService)Activator.CreateInstance(asm.GetType("Convocatoria.Infrastructure.StageResults.ResumeEvaluationService")!,db,options)!;
void Check(bool pass,string message){if(!pass)throw new Exception(message);}
var corrected=await db.ResultadosEtapa.Include(x=>x.Rectificacion).Include(x=>x.ConvocatoriaEtapa).Where(x=>x.Rectificacion!=null).ToListAsync();
Check(corrected.Count>0,"Missing correction fixtures");
foreach(var result in corrected){
 var stage=result.ConvocatoriaEtapa;
 if(stage.CodigoTipoEtapa==StageCodes.ResumeEvaluation){
  var evaluation=(await resume.GetEvaluationAsync(result.CodigoInscripcion,default))!;
  result.Rectificacion!.EvaluacionCorregidaJson=System.Text.Json.JsonSerializer.Serialize(
   new CorrectionEvaluationDto(1,stage.CodigoTipoEtapa,result.CodigoInscripcion)
   { Resume=evaluation with { TotalScore=result.Rectificacion.PuntajeNuevo ?? 80m } });
 }
 stage.ResultadosPublicados=true;stage.ResultadosPosterioresPublicados=false;
 await db.SaveChangesAsync();
 var before=(await pub.GetDashboardAsync(result.CodigoInscripcion,default))!.Stages.Single(x=>x.StageId==stage.Id);
 Check(before.Decision==result.Decision && before.Score==result.Puntaje && before.Justification==result.Justificacion,"Original summary leaked correction");
 Check(!before.CorrectedByClaim && before.CorrectedAt==null,"Correction metadata leaked");
 Check(!before.CanFileClaim,"Second claim allowed");
 Check(before.Claim is { Status: ClaimStatuses.Filed, HasPublishedResponse: false, ResponseOutcome: null, ResponseFileName: null, RespondedAt: null },"Claim response leaked before publication");
 Check(await pub.GetClaimResponseAsync(result.CodigoInscripcion,before.Claim!.ClaimId,default)==null,"Direct response download allowed before publication");
 if(stage.CodigoTipoEtapa==StageCodes.ResumeEvaluation){
  var original=await db.EvaluacionesHojaVida.AsNoTracking().SingleAsync(x=>x.CodigoInscripcion==result.CodigoInscripcion);
  Check(before.ResumeScoreBreakdown!.OriginalTotalScore==original.PuntajeTotal,"Resume detail leaked correction");
  var privateGetter=resume.GetType().GetMethod("GetEvaluationAsync",BindingFlags.NonPublic|BindingFlags.Instance)!;
  var publicEvaluation=await (Task<ResumeEvaluationDto?>)privateGetter.Invoke(resume,new object[]{result.CodigoInscripcion,CancellationToken.None,true})!;
  Check(publicEvaluation!.TotalScore==original.PuntajeTotal,"Public PDF source leaked correction");
  Check((await resume.GetEvaluationAsync(result.CodigoInscripcion,default))!.TotalScore==result.Rectificacion!.PuntajeNuevo,"Internal correction hidden");
 }
 stage.ResultadosPosterioresPublicados=true;stage.FechaPublicacionPosteriores=DateTimeOffset.UtcNow;
 await db.SaveChangesAsync();
 var after=(await pub.GetDashboardAsync(result.CodigoInscripcion,default))!.Stages.Single(x=>x.StageId==stage.Id);
 Check(after.Decision==result.Rectificacion!.DecisionNueva && after.Score==result.Rectificacion.PuntajeNuevo,"Published correction missing");
 Check(after.CorrectedByClaim && !after.CanFileClaim,"Published metadata or claim guard wrong");
 var claim=await db.Reclamaciones.AsNoTracking().Include(x=>x.Respuesta).SingleAsync(x=>x.Id==after.Claim!.ClaimId);
 Check(after.Claim!.HasPublishedResponse==(claim.Respuesta?.Publicada==true),"Response visibility incorrect after publication");
 Check(after.Claim.ResponseOutcome==(claim.Respuesta?.Publicada==true ? claim.SentidoRespuesta : null),"Claim outcome incorrect after publication");
 if(stage.CodigoTipoEtapa==StageCodes.ResumeEvaluation){
  Check(after.ResumeScoreBreakdown!.OriginalTotalScore==result.Rectificacion.PuntajeNuevo,"Published detail missing correction");
  var getter=resume.GetType().GetMethod("GetEvaluationAsync",BindingFlags.NonPublic|BindingFlags.Instance)!;
  var evaluation=await (Task<ResumeEvaluationDto?>)getter.Invoke(resume,new object[]{result.CodigoInscripcion,CancellationToken.None,true})!;
  Check(evaluation!.TotalScore==result.Rectificacion.PuntajeNuevo,"Published PDF source missing correction");
 }
 Console.WriteLine($"OK {stage.CodigoTipoEtapa}: preliminary until publication; correction after publication; no second claim.");
}
await tx.RollbackAsync();
