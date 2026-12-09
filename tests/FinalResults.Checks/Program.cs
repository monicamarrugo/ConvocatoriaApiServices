using System.Reflection;
using Convocatoria.Application.StageResults;

var assembly = Assembly.Load("Convocatoria.Infrastructure");
var calc = assembly.GetType("Convocatoria.Infrastructure.StageResults.FinalResultsCalculation", true)!;
object Calculate(decimal? hv, decimal? ca) => calc.GetMethod("Calculate")!.Invoke(null, [hv, ca])!;
object? Value(object value, string name) => value.GetType().GetProperty(name)!.GetValue(value);
void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
foreach (var (hv, ca, total, decision) in new (decimal?, decimal?, decimal?, string)[] {
    (80, 90, 84, "ELEGIBLE"), (70, 70, 70, "ELEGIBLE"), (60, 80, 68, "NO_ELEGIBLE"),
    (null, 90, null, "PENDIENTE"), (80, null, null, "PENDIENTE"), (null, null, null, "PENDIENTE"),
    (0, 0, 0, "NO_ELEGIBLE"), (100, 100, 100, "ELEGIBLE"), (69.999m, 70, 69.9994m, "NO_ELEGIBLE"),
    (60, 100, 76, "NO_ELEGIBLE"), (100, 60, 84, "NO_ELEGIBLE"),
    (69.9999m, 100, 81.9999m, "NO_ELEGIBLE"), (100, 69.9999m, 88, "NO_ELEGIBLE") })
{
    var value = Calculate(hv, ca);
    Check((decimal?)Value(value, "Total") == total && (string)Value(value, "Decision")! == decision, "Calculation case failed");
}
Console.WriteLine("13 casos de cálculo, etapas eliminatorias y pendientes: OK");

var serviceType = assembly.GetType("Convocatoria.Infrastructure.StageResults.ConsolidatedActService", true)!;
var snapshotType = serviceType.GetNestedType("ResultSnapshot", BindingFlags.NonPublic)!;
var constructor = snapshotType.GetConstructors().Single();
object Snapshot(decimal hv, decimal ca, string decision = "ELEGIBLE")
{
    var args = constructor.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
    void Set(string n, object? v) => args[Array.FindIndex(constructor.GetParameters(), p => p.Name == n)] = v;
    Set("ResultId", 1L); Set("RegistrationCode", "QA-1"); Set("Decision", decision);
    Set("ResumeScore", hv); Set("AcademicScore", ca); Set("ResumeWeightedScore", hv * .6m); Set("AcademicWeightedScore", ca * .4m);
    Set("Score", hv * .6m + ca * .4m);
    return constructor.Invoke(args);
}
string Hash(object item) {
    var array = Array.CreateInstance(snapshotType, 1); array.SetValue(item, 0);
    return (string)serviceType.GetMethod("ComputeSourceHash", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [array, 1, StageCodes.FinalResults])!;
}
Check(Hash(Snapshot(80, 90)) != Hash(Snapshot(90, 75)), "Source change with same total must invalidate act");
Check(Hash(Snapshot(80, 90)) != Hash(Snapshot(80, 90, "PENDIENTE")), "Pending change must invalidate act");
Console.WriteLine("Invalidación por cambios de origen (incluso mismo total): OK");

