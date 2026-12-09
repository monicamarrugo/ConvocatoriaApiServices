using System.Reflection;
using Convocatoria.Application.StageResults;
var assembly = Assembly.Load("Convocatoria.Infrastructure");
var service = assembly.GetType("Convocatoria.Infrastructure.StageResults.ConsolidatedActService", true)!;
var flags = BindingFlags.Static | BindingFlags.NonPublic;
if (!(bool)service.GetMethod("HasInstitutionalFormat", flags)!.Invoke(null, [StageCodes.PsychologicalTest])!) throw new Exception("Psychological format unavailable");
foreach (var (decision, label) in new[] { (StageDecisions.Admitted, "APROBADO"), (StageDecisions.NotAdmitted, "NO APROBADO") })
    if ((string)service.GetMethod("ResultLabel", flags)!.Invoke(null, [decision, StageCodes.PsychologicalTest])! != label) throw new Exception("Incorrect label");
var rowType = assembly.GetType("Convocatoria.Infrastructure.StageResults.PsychologicalConsolidatedRow", true)!;
var generator = assembly.GetType("Convocatoria.Infrastructure.StageResults.PsychologicalConsolidatedActPdfGenerator", true)!;
var output = Path.GetFullPath("../tmp/pdfs"); Directory.CreateDirectory(output);
foreach (var count in new[] { 1, 14, 29 }) {
    var rows = Array.CreateInstance(rowType, count);
    for (var i = 0; i < count; i++) rows.SetValue(Activator.CreateInstance(rowType,
        i + 1, "PER-001", $"CONV-2026-REGISTRO-{i + 1:00000}", "1234567890", "FACULTAD DE CIENCIAS ECONÓMICAS",
        "ADMINISTRACIÓN DE EMPRESAS", i % 2 == 0 ? "APROBADO" : "NO APROBADO"), i);
    var pdf = (byte[])generator.GetMethod("Generate")!.Invoke(null, [rows, Path.GetFullPath("src/Convocatoria.Api/Assets/udc-logo.png")])!;
    File.WriteAllBytes(Path.Combine(output, $"psychological-consolidated-{count}.pdf"), pdf);
}
Console.WriteLine("OK: psychological format, labels and PDFs for 1, 14 and 29 applicants.");
