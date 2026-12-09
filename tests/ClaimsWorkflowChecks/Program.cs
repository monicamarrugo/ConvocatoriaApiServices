using System.Reflection;
using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Convocatoria.Domain.Security;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
var cs=Environment.GetEnvironmentVariable("CLAIMS_QA_CONNECTION")!;
if(!new NpgsqlConnectionStringBuilder(cs).Database!.StartsWith("udc_claims_qa_")) throw new Exception("QA only");
await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(cs).Options);
var assembly=Assembly.Load("Convocatoria.Infrastructure");
T Make<T>(string name,params object?[] args) => (T)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults."+name)!,args)!;
void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
var folder=Path.GetFullPath("tmp/claims-change/tests");
var options=Options.Create(new StageDocumentOptions{ConsolidatedActsDirectory=folder,ResultActsDirectory=folder,
 InstitutionalLogoPath=Path.GetFullPath("ConvocatoriaApiServices/src/Convocatoria.Api/Assets/udc-logo.png")});
var scope=new Scope();
var min=Make<IStageResultService>("StageResultService",db,options);
var resume=Make<IResumeEvaluationService>("ResumeEvaluationService",db,options);
var academic=Make<IAcademicCompetencyService>("AcademicCompetencyService",db,options);
var acts=Make<IConsolidatedActService>("ConsolidatedActService",db,options,scope);
var service=Make<IStagePublicationService>("StagePublicationService",db,scope,options,acts,min,resume,academic);
var pub=Make<IPublicResultsService>("PublicResultsService",db,options);
var user=await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM usuario LIMIT 1").SingleAsync();
foreach(var code in new[]{StageCodes.MinimumRequirements,StageCodes.ResumeEvaluation,StageCodes.AcademicCompetencies}){
 var stage=await db.ConvocatoriasEtapa.FirstAsync(x=>x.CodigoTipoEtapa==code);
 var candidates=await db.ResultadosEtapa.Where(x=>x.ConvocatoriaEtapaId==stage.Id
   && !db.Reclamaciones.Any(c=>c.ConvocatoriaEtapaId==stage.Id && c.CodigoInscripcion==x.CodigoInscripcion)).ToListAsync();
 ResultadoEtapa? result=null;
 foreach(var c in candidates){
  if(code==StageCodes.ResumeEvaluation && (await resume.GetEvaluationAsync(c.CodigoInscripcion,default))?.Evaluated!=true)continue;
  if(code==StageCodes.AcademicCompetencies && (await academic.GetWorkspaceAsync(c.CodigoInscripcion,null,default))?.Consolidation?.Current!=true)continue;
  result=c;break;
 }
 Check(result is not null,"No fixture "+code);
 result!.Decision=StageDecisions.NotAdmitted; // test upgrade without changing original detail
 stage.ResultadosPublicados=true;
 var claim=new Reclamacion{ConvocatoriaEtapaId=stage.Id,CodigoInscripcion=result.CodigoInscripcion,Radicado="QA-"+Guid.NewGuid().ToString("N"),
 Argumentacion="Prueba aislada de corrección",Estado=ClaimStatuses.Answered,SentidoRespuesta=ClaimResponseOutcomes.Granted,
 FechaRadicacion=DateTimeOffset.UtcNow,FechaActualizacion=DateTimeOffset.UtcNow,UsuarioDecisionRespuestaId=user,FechaDecisionRespuesta=DateTimeOffset.UtcNow,ObservacionRespuesta="Decisión para prueba aislada"};
 db.Reclamaciones.Add(claim);await db.SaveChangesAsync();
 Check(await service.GetCorrectionEvaluationAsync(claim.Id,default) is null,"Unauthorized editor");
 claim.AutorizacionRectificacion=new(){Estado=ResultCorrectionAuthorizationStatuses.Authorized,UsuarioAutorizacionId=user,FechaAutorizacion=DateTimeOffset.UtcNow};
 await db.SaveChangesAsync();
 scope.Allowed=false;
 Check(await service.GetCorrectionEvaluationAsync(claim.Id,default) is null,"Scope bypass");
 scope.Allowed=true;
 var original=await service.GetCorrectionEvaluationAsync(claim.Id,default);Check(original!=null,"Editor absent "+code);
 CorrectionEvaluationValues values;
 decimal? expected=null;
 if(original!.Minimum is {} m)values=new(Requirements:m.Requirements.Select(x=>new MinimumRequirementValue(x.DocumentCode,"CUMPLE","Revisado en reclamación")).ToArray());
 else if(original.Resume is {} h){
  values=new(Selections:Array.Empty<ResumeSelectionValue>());expected=0;
 }else{
  var a=original.Academic!;
  values=new(AcademicScores:a.Rubric.Items.Select(x=>new AcademicCorrectionValue(x.Code,x.Levels.Max(v=>v.Value))).ToArray());
  expected=a.Rubric.Items.Sum(x=>decimal.Round(x.Levels.Max(v=>v.Value)*x.Weight/100m,4,MidpointRounding.AwayFromZero));
 }
 if(original.Academic is {} boundaryAcademic) {
  var method=service.GetType().GetMethod("CalculateCorrectedAsync",BindingFlags.Instance|BindingFlags.NonPublic)!;
  foreach(var score in new[]{69m,70m}) {
   var boundaryValues=new CorrectionEvaluationValues(AcademicScores:boundaryAcademic.Rubric.Items.Select(x=>new AcademicCorrectionValue(x.Code,score)).ToArray());
   var boundary=await (Task<CorrectionEvaluationDto?>)method.Invoke(service,[original,boundaryValues,"Justificación de prueba",CancellationToken.None])!;
   Check(boundary?.Academic?.Consolidation?.Decision==(score==70?StageDecisions.Admitted:StageDecisions.NotAdmitted),"70 point boundary");
  }
 }
 var command=new CorrectClaimResultCommand(claim.Id,"NO_ADMITIDO",0,"Corrección comprobada en prueba aislada",user,values);
 var invalid=await service.CorrectClaimResultAsync(command with{Evaluation=new()},default);Check(!invalid.Succeeded,"Invalid payload accepted");
 var rawOriginal=await db.ResultadosEtapa.AsNoTracking().SingleAsync(x=>x.Id==result.Id);
 var evaluatorsBefore=await db.Evaluacion_Competencia.AsNoTracking().Where(x=>x.codigo_inscripcion==result.CodigoInscripcion).Select(x=>new{x.id,x.total,x.fecha_actualizacion}).ToArrayAsync();
 var saved=await service.CorrectClaimResultAsync(command,default);Check(saved.Succeeded,saved.Message);
 db.ChangeTracker.Clear();
 var rect=await db.RectificacionesResultadoEtapa.SingleAsync(x=>x.ReclamacionId==claim.Id);
 Check(rect.EvaluacionOriginalJson!=null && rect.EvaluacionCorregidaJson!=null,"Missing history");
 Check(rect.PuntajeNuevo==expected,"Incorrect score");
 if(code==StageCodes.MinimumRequirements)Check(rect.DecisionNueva==StageDecisions.Admitted,"Minimum auto decision");
 Check(!(await service.CorrectClaimResultAsync(command,default)).Succeeded,"Authorization reused");
 var current=await db.ResultadosEtapa.AsNoTracking().SingleAsync(x=>x.Id==result.Id);
 Check(current.Decision==rawOriginal.Decision && current.Puntaje==rawOriginal.Puntaje,"Original result overwritten");
 var evaluatorsAfter=await db.Evaluacion_Competencia.AsNoTracking().Where(x=>x.codigo_inscripcion==result.CodigoInscripcion).Select(x=>new{x.id,x.total,x.fecha_actualizacion}).ToArrayAsync();
 Check(JsonSerializer.Serialize(evaluatorsBefore)==JsonSerializer.Serialize(evaluatorsAfter),"Individual evaluators changed");
 var dashboard=await pub.GetDashboardAsync(result.CodigoInscripcion,default);
 var publicStage=dashboard!.Stages.Single(x=>x.StageCode==code);
 Check(publicStage.Decision==rect.DecisionNueva && publicStage.Score==expected,"Public result inconsistent");
 if(code==StageCodes.MinimumRequirements)Check(publicStage.MinimumRequirements!.All(x=>x.Outcome=="CUMPLE"),"Minimum details stale");
 if(code==StageCodes.ResumeEvaluation)Check(publicStage.ResumeScoreBreakdown!.OriginalTotalScore==expected,"Resume details stale");
 if(code==StageCodes.AcademicCompetencies)Check(publicStage.AcademicBreakdown!.OriginalTotalScore==expected,"Academic details stale");
 var consolidated=await acts.GetDashboardAsync(stage.CodigoConvocatoria,default);
 var row=consolidated!.Stages.Single(x=>x.StageId==stage.Id).IndividualActs.Single(x=>x.RegistrationCode==result.CodigoInscripcion);
 Check(row.EnteredByClaim==(rect.DecisionNueva==StageDecisions.Admitted),"Claim entry marker");
 Console.WriteLine("OK corrección, historial, cálculo, acceso y consulta: "+code);
}

// Definitive lifecycle uses only the isolated QA database.
var finalStage=await db.ConvocatoriasEtapa.FirstAsync(x=>x.CodigoTipoEtapa==StageCodes.MinimumRequirements);
finalStage.ResultadosPublicados=true;
finalStage.FechaFinReclamaciones=DateTimeOffset.UtcNow.AddDays(1);
await db.SaveChangesAsync();
Check(await acts.GenerateAsync(finalStage.Id,user,default,true) is null,"Open claim period accepted");
finalStage.FechaFinReclamaciones=DateTimeOffset.UtcNow.AddDays(-1);
finalStage.ReclamacionesHabilitadas=false;
var allClaims=await db.Reclamaciones.Include(x=>x.Respuesta).Include(x=>x.Rectificacion).Where(x=>x.ConvocatoriaEtapaId==finalStage.Id).ToListAsync();
foreach(var c in allClaims){
 c.SentidoRespuesta=c.Rectificacion is null?ClaimResponseOutcomes.Denied:ClaimResponseOutcomes.Granted;
 c.UsuarioDecisionRespuestaId=user;c.FechaDecisionRespuesta=DateTimeOffset.UtcNow;c.ObservacionRespuesta="Respuesta prueba";
 c.Estado=ClaimStatuses.Answered;
 c.Respuesta ??= new RespuestaReclamacion{NombreOriginal="respuesta.pdf",NombreAlmacenado="respuesta.pdf",RutaRelativa="respuesta.pdf",
 TipoContenido="application/pdf",Tamano=10,HashSha256=new string('a',64),UsuarioRespuestaId=user,FechaRespuesta=DateTimeOffset.UtcNow,Publicada=true};
}
var registrations=await db.Inscripcion_Convocatorias.Where(x=>x.codigo_convocatoria==finalStage.CodigoConvocatoria).Select(x=>x.codigo).ToArrayAsync();
foreach(var c in registrations){
 if(!await db.ResultadosEtapa.AnyAsync(x=>x.ConvocatoriaEtapaId==finalStage.Id && x.CodigoInscripcion==c))
 db.ResultadosEtapa.Add(new ResultadoEtapa{ConvocatoriaEtapaId=finalStage.Id,CodigoInscripcion=c,Decision=StageDecisions.NotAdmitted,
 Justificacion="QA sin resultado previo",UsuarioEvaluadorId=user,FechaResultado=DateTimeOffset.UtcNow,FechaActualizacion=DateTimeOffset.UtcNow});
}
await db.SaveChangesAsync();
var ordinary=await acts.GenerateAsync(finalStage.Id,user,default);
var definitive=await acts.GenerateAsync(finalStage.Id,user,default,true);
Check(ordinary!=null && definitive!=null,"Definitive not generated after closure");
var ordinaryUpload=await acts.UploadSignedAsync(finalStage.Id,new PdfUpload("ordinaria.pdf","application/pdf",ordinary!.Content.Length,ordinary.Content),user,default);
Check(ordinaryUpload.Succeeded,ordinaryUpload.Message);
var definitiveUpload=await acts.UploadSignedAsync(finalStage.Id,new PdfUpload("definitiva.pdf","application/pdf",definitive!.Content.Length,definitive.Content),user,default,true);
Check(definitiveUpload.Succeeded,definitiveUpload.Message);
var normalFile=await acts.GetSignedAsync(finalStage.Id,default);
var definitiveFile=await acts.GetSignedAsync(finalStage.Id,default,true);
Check(normalFile?.FileName=="ordinaria.pdf" && definitiveFile?.FileName=="definitiva.pdf","Act types mixed");
normalFile!.Content.Dispose();definitiveFile!.Content.Dispose();
var summary=(await acts.GetDashboardAsync(finalStage.CodigoConvocatoria,default))!.Stages.Single(x=>x.StageId==finalStage.Id);
Check(summary.LatestVersion!=null && summary.DefinitiveVersion!=null && summary.LatestVersion.Id!=summary.DefinitiveVersion.Id,"Versions mixed");
scope.Global=false;
Check(await acts.GenerateAsync(finalStage.Id,user,default,true) is null,"Unit generated institutional act");
scope.Global=true;
var changed=await db.ResultadosEtapa.FirstAsync(x=>x.ConvocatoriaEtapaId==finalStage.Id && x.Rectificacion==null);
changed.Decision=changed.Decision==StageDecisions.Admitted?StageDecisions.NotAdmitted:StageDecisions.Admitted;
await db.SaveChangesAsync();
summary=(await acts.GetDashboardAsync(finalStage.CodigoConvocatoria,default))!.Stages.Single(x=>x.StageId==finalStage.Id);
Check(summary.DefinitiveVersion!.RequiresRegeneration,"Stale definitive accepted");
Console.WriteLine("OK actas definitivas: plazo, cierre, generación, firma, separación de versiones, permisos y desactualización.");
var rowType=assembly.GetType("Convocatoria.Infrastructure.StageResults.MinimumRequirementsConsolidatedRow")!;
var generator=assembly.GetType("Convocatoria.Infrastructure.StageResults.DefinitiveResultsActPdfGenerator")!;
foreach(var code in new[]{StageCodes.MinimumRequirements,StageCodes.ResumeEvaluation,StageCodes.AcademicCompetencies}){
 var rows=Array.CreateInstance(rowType,12);
 for(int i=0;i<12;i++)rows.SetValue(Activator.CreateInstance(rowType,i+1,"001","REG-QA-"+i,"12345678",
 "Ciencias Económicas","Administración de Empresas",code==StageCodes.MinimumRequirements?"ADMITIDO":"APROBADO"),i);
 var pdf=(byte[])generator.GetMethod("Generate")!.Invoke(null,[rows,options.Value.InstitutionalLogoPath,code])!;
 File.WriteAllBytes(Path.Combine(folder,code+".pdf"),pdf);
}
Console.WriteLine("PDF de las tres etapas generados.");
public class Scope:ICommissionScopeService{
 public bool Allowed=true;public bool Global=true;public bool HasGlobalScope=>Global;public int? CurrentCommissionId=>null;
 public bool CommissionExists(int i)=>Allowed;public bool CanAccessCommission(int i)=>Allowed;
 public bool CanAccessProfile(string s)=>Allowed;public bool CanAccessRegistration(string s)=>Allowed;
 public bool CanAccessRegistrations(IEnumerable<string> s)=>Allowed;
}



