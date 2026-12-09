using System.Reflection;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
var connection=Environment.GetEnvironmentVariable("PUBLICATION_QA_CONNECTION")!;
var parsed=new NpgsqlConnectionStringBuilder(connection);
if(parsed.Host!="localhost" || !parsed.Database!.StartsWith("udc_publication_qa_"))throw new Exception("Only local QA clone allowed");
await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
var asm=Assembly.Load("Convocatoria.Infrastructure");
T Make<T>(string name,params object?[] args)=>(T)Activator.CreateInstance(asm.GetType("Convocatoria.Infrastructure.StageResults."+name)!,args)!;
void Check(bool pass,string message){if(!pass)throw new Exception(message);}
var folder=Path.GetFullPath("tmp/publication-types/tests");Directory.CreateDirectory(folder);
var logo=Path.GetFullPath("ConvocatoriaApiServices/src/Convocatoria.Api/Assets/udc-logo.png");
var options=Options.Create(new StageDocumentOptions { PublishedResultsDirectory=folder,ConsolidatedActsDirectory=folder,
 ResultActsDirectory=folder,InstitutionalLogoPath=logo });
var scope=new Scope();var acts=Make<IConsolidatedActService>("ConsolidatedActService",db,options,scope);
var service=Make<IStagePublicationService>("StagePublicationService",db,scope,options,acts,
 Make<IStageResultService>("StageResultService",db,options),Make<IResumeEvaluationService>("ResumeEvaluationService",db,options),
 Make<IAcademicCompetencyService>("AcademicCompetencyService",db,options));
var pub=Make<IPublicResultsService>("PublicResultsService",db,options);
var rt=asm.GetType("Convocatoria.Infrastructure.StageResults.MinimumRequirementsConsolidatedRow")!;
var rows=Array.CreateInstance(rt,12);
for(int i=0;i<12;i++) rows.SetValue(Activator.CreateInstance(rt,i+1,"001","REG-PRUEBA-"+i,"12345678","Ciencias Económicas","Administración de Empresas","ADMITIDO"),i);
byte[] Generate(string type,params object[] args)=>(byte[])asm.GetType("Convocatoria.Infrastructure.StageResults."+type)!.GetMethod("Generate")!.Invoke(null,args)!;
var preliminary=Generate("MinimumRequirementsConsolidatedActPdfGenerator",rows,logo);
File.WriteAllBytes(Path.Combine(folder,"preliminar-requisitos.pdf"),preliminary);
byte[] posterior=[];
foreach(var code in new[]{StageCodes.MinimumRequirements,StageCodes.ResumeEvaluation,StageCodes.AcademicCompetencies}){
 posterior=Generate("DefinitiveResultsActPdfGenerator",rows,logo,code);
 File.WriteAllBytes(Path.Combine(folder,"posterior-"+code+".pdf"),posterior);
}
var wrt=asm.GetType("Convocatoria.Infrastructure.StageResults.WeightedConsolidatedRow")!;
var wrows=Array.CreateInstance(wrt,16);
for(int i=0;i<16;i++)wrows.SetValue(Activator.CreateInstance(wrt,i+1,"001","REG-PRUEBA-"+i,"12345678","Ciencias Económicas","Administración de Empresas",80m,"APROBADO"),i);
foreach(var (title,weight,name) in new[]{("ESTUDIO Y VALORACIÓN DE HOJA DE VIDA",.6m,"hoja-vida"),("PRUEBA DE COMPETENCIAS ACADÉMICAS",.4m,"competencias")})
 File.WriteAllBytes(Path.Combine(folder,"preliminar-"+name+".pdf"),Generate("WeightedConsolidatedActPdfGenerator",wrows,"LISTADO PRELIMINAR "+title,weight,logo));

var user=await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM usuario LIMIT 1").SingleAsync();
var stage=await db.ConvocatoriasEtapa.Include(x=>x.TipoEtapa).FirstAsync(x=>x.CodigoTipoEtapa==StageCodes.MinimumRequirements && db.ResultadosEtapa.Any(r=>r.ConvocatoriaEtapaId==x.Id));
PdfUpload Upload(string name,byte[] bytes)=>new(name,"application/pdf",bytes.Length,new MemoryStream(bytes));
async Task SetPreliminary(bool published, bool replace=false){
 var result=await service.UpdateStageAsync(new(stage.Id,published,false,stage.FechaInicioReclamaciones,stage.FechaFinReclamaciones,
 replace?Upload("preliminar.pdf",preliminary):null,user),default);
 Check(result.Succeeded,result.Message);
}
async Task<List<PublishedStageDocumentDto>> Listed()=> (await service.GetPublishedDocumentsAsync(default)).Where(x=>x.StageId==stage.Id).ToList();
stage.FechaInicioReclamaciones=DateTimeOffset.UtcNow.AddDays(-2);stage.FechaFinReclamaciones=DateTimeOffset.UtcNow.AddDays(1);
await db.SaveChangesAsync();
await SetPreliminary(true,true);
var before=(await Listed()).Single();
Check(!before.AfterClaims,"Preliminary classified incorrectly");
Check(!(await service.UpdateAfterClaimsAsync(stage.Id,true,Upload("posterior.pdf",posterior),user,default)).Succeeded,"Open period accepted");
stage.FechaFinReclamaciones=DateTimeOffset.UtcNow.AddDays(-1);
var claims=await db.Reclamaciones.Include(x=>x.Respuesta).Include(x=>x.Rectificacion).Where(x=>x.ConvocatoriaEtapaId==stage.Id).ToListAsync();
foreach(var c in claims){
 c.SentidoRespuesta=c.Rectificacion is null?ClaimResponseOutcomes.Denied:ClaimResponseOutcomes.Granted;
 c.UsuarioDecisionRespuestaId=user;c.FechaDecisionRespuesta=DateTimeOffset.UtcNow;c.ObservacionRespuesta="Prueba aislada";
 c.Respuesta ??=new(){NombreOriginal="respuesta.pdf",NombreAlmacenado="respuesta.pdf",RutaRelativa="respuesta.pdf",TipoContenido="application/pdf",Tamano=1,
 HashSha256=new string('a',64),UsuarioRespuestaId=user,FechaRespuesta=DateTimeOffset.UtcNow,Publicada=true};
}
foreach(var code in await db.Inscripcion_Convocatorias.Where(x=>x.codigo_convocatoria==stage.CodigoConvocatoria).Select(x=>x.codigo).ToArrayAsync()){
 if(!await db.ResultadosEtapa.AnyAsync(x=>x.ConvocatoriaEtapaId==stage.Id&&x.CodigoInscripcion==code))
 db.ResultadosEtapa.Add(new(){ConvocatoriaEtapaId=stage.Id,CodigoInscripcion=code,Decision=StageDecisions.Admitted,Justificacion="Prueba aislada",
 UsuarioEvaluadorId=user,FechaResultado=DateTimeOffset.UtcNow,FechaActualizacion=DateTimeOffset.UtcNow});
}
await db.SaveChangesAsync();
var saved=await service.UpdateAfterClaimsAsync(stage.Id,false,Upload("posterior.pdf",posterior),user,default);Check(saved.Succeeded,saved.Message);
var after=await db.DocumentosPublicacionEtapa.SingleAsync(x=>x.ConvocatoriaEtapaId==stage.Id&&x.EsPosteriorReclamaciones&&x.Activo);
Check((await Listed()).Count==1 && await service.GetPublishedDocumentAsync(after.Id,default) is null,"Draft exposed");
Check((await service.UpdateAfterClaimsAsync(stage.Id,true,null,user,default)).Succeeded,"Publish posterior failed");
Check((await Listed()).Count==2,"Both PDFs not preserved");
await SetPreliminary(false);
Check((await Listed()).Single().AfterClaims,"Withdrawing preliminary hid posterior");
Check(await service.GetPublishedDocumentAsync(before.DocumentId,default) is null,"Preliminary remains downloadable");
var codeForPublic=await db.ResultadosEtapa.Where(x=>x.ConvocatoriaEtapaId==stage.Id).Select(x=>x.CodigoInscripcion).FirstAsync();
Check((await pub.GetDashboardAsync(codeForPublic,default))!.Stages.Single(x=>x.StageId==stage.Id).Published,"Individual current result hidden");
Check((await service.UpdateAfterClaimsAsync(stage.Id,true,Upload("posterior-v2.pdf",posterior),user,default)).Succeeded,"Replace posterior failed");
Check(await service.GetPublishedDocumentAsync(after.Id,default) is null,"Replaced document still downloadable");
await SetPreliminary(true,true);
Check((await Listed()).Count==2,"Replacing preliminary lost posterior");
Check((await service.UpdateAfterClaimsAsync(stage.Id,false,null,user,default)).Succeeded,"Withdraw posterior failed");
Check((await Listed()).Count==1 && !(await Listed()).Single().AfterClaims,"Withdrawing posterior hid preliminary");
var dto=(await service.GetStagesAsync(stage.CodigoConvocatoria,default)).Single(x=>x.StageId==stage.Id);
Check(dto.Document!=null&&dto.AfterClaimsDocument!=null&&!dto.AfterClaimsPublished,"Management DTO inconsistent");
scope.Global=false;
Check(!(await service.UpdateAfterClaimsAsync(stage.Id,true,null,user,default)).Succeeded,"Unit can publish");
scope.Global=true;
var noClaims=await db.ConvocatoriasEtapa.FirstAsync(x=>!x.TipoEtapa.PermiteReclamacion);
Check(!(await service.UpdateAfterClaimsAsync(noClaims.Id,true,Upload("invalid.pdf",posterior),user,default)).Succeeded,"Stage without claims accepted");
Console.WriteLine("OK: cierre, borrador privado, dos publicaciones, retiro y reemplazo independientes, descarga por ID, resultado individual, permisos y etapas sin reclamaciones.");
Console.WriteLine("Seis PDF de muestra generados.");
public class Scope:ICommissionScopeService {
 public bool Global=true;public bool HasGlobalScope=>Global;public int? CurrentCommissionId=>null;
 public bool CommissionExists(int id)=>true;public bool CanAccessCommission(int id)=>true;
 public bool CanAccessProfile(string code)=>true;public bool CanAccessRegistration(string code)=>true;
 public bool CanAccessRegistrations(IEnumerable<string> codes)=>true;
}

