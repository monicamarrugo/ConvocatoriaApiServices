using System.Reflection; using Convocatoria.Application.StageResults; var asm=Assembly.Load("Convocatoria.Infrastructure"); var folder=Path.GetFullPath("tmp/publication-types/tests"); var logo=Path.GetFullPath("ConvocatoriaApiServices/src/Convocatoria.Api/Assets/udc-logo.png");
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

var prt=asm.GetType("Convocatoria.Infrastructure.StageResults.PsychologicalConsolidatedRow")!;
var prows=Array.CreateInstance(prt,1);
prows.SetValue(Activator.CreateInstance(prt,1,"001","REG-PRUEBA","12345678","Ciencias Económicas","Administración de Empresas","APROBADO"),0);
File.WriteAllBytes(Path.Combine(folder,"psicologica.pdf"),Generate("PsychologicalConsolidatedActPdfGenerator",prows,logo));
