using System.Reflection;
using System.Security.Claims;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Convocatoria.Domain.Security;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Ef_Postgres_Db") ?? throw new Exception("Local connection required");
Check(new NpgsqlConnectionStringBuilder(connection).Host is "localhost" or "127.0.0.1" or "::1", "Local database only");
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
var assembly = Assembly.Load("Convocatoria.Infrastructure");
var directory = Path.Combine(Path.GetTempPath(), "udc-commission-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
await File.WriteAllTextAsync(Path.Combine(directory, "test.pdf"), "%PDF-1.4 test fixture");
await using var transaction = await db.Database.BeginTransactionAsync();
try
{
    ICommissionScopeService Scope(string role, int? commissionId = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (commissionId.HasValue) claims.Add(new(SecurityClaimNames.CommissionId, commissionId.Value.ToString()));
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } };
        return (ICommissionScopeService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.Authorization.CommissionScopeService", true)!, accessor, db)!;
    }
    IConsolidatedActService Service(string role, int? commissionId = null)
    {
        var scope = Scope(role, commissionId);
        return (IConsolidatedActService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults.ConsolidatedActService", true)!, db,
            Options.Create(new StageDocumentOptions { ResultActsDirectory = directory }), scope)!;
    }
    var callCode = await db.ConvocatoriasEtapa.Where(s => s.CodigoTipoEtapa == StageCodes.FinalResults)
        .OrderByDescending(s => db.Inscripcion_Convocatorias.Count(r => r.codigo_convocatoria == s.CodigoConvocatoria))
        .Select(s => s.CodigoConvocatoria).FirstAsync();
    var registrations = await db.Inscripcion_Convocatorias.Where(r => r.codigo_convocatoria == callCode).ToListAsync();
    Check(registrations.Count >= 2, "Fixture needs two registrations");
    var fixtureProfiles = await db.Perfiles.Select(p => p.codigo).Take(2).ToArrayAsync();
    Check(fixtureProfiles.Length == 2, "Fixture needs two profiles");
    var commissionIds = new int[2];
    var nextCommissionId = await db.Comision_Convocatorias.MaxAsync(c => c.id) + 100;
    var nextProfileAssignmentId = await db.FacultadPerfil.MaxAsync(p => p.id) + 100;
    for (int i = 0; i < 2; i++)
    {
        var commission = new ConvocatoriaApiServices.Models.Comision_Convocatoria { id = nextCommissionId + i,
            nombre = "QA Commission", facultad = "QA", usuario = "QA-" + Guid.NewGuid().ToString("N")[..12], password = "QA", tipoUsuario = "EVALUADOR" };
        db.Comision_Convocatorias.Add(commission); await db.SaveChangesAsync();
        commissionIds[i] = commission.id;
        registrations[i].codigo_perfil = fixtureProfiles[i];
        db.FacultadPerfil.Add(new() { id = nextProfileAssignmentId + i, facultad = "QA", programa = "QA", perfil = fixtureProfiles[i], id_comision = commission.id });
    }
    await db.SaveChangesAsync();
    var profiles = await db.FacultadPerfil.ToListAsync();
    var stage = await db.ConvocatoriasEtapa.SingleAsync(s => s.CodigoConvocatoria == callCode && s.CodigoTipoEtapa == StageCodes.MinimumRequirements);
    var userId = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM public.usuario LIMIT 1").SingleAsync();
    var fixtureActs = new List<(string Profile, long Id)>();
    foreach (var commissionId in commissionIds)
    {
        var profile = profiles.First(p => p.id_comision == commissionId && registrations.Any(r => r.codigo_perfil == p.perfil)).perfil;
        var registration = registrations.First(r => r.codigo_perfil == profile);
        var result = await db.ResultadosEtapa.Include(r => r.Acta).SingleOrDefaultAsync(r => r.ConvocatoriaEtapaId == stage.Id && r.CodigoInscripcion == registration.codigo);
        if (result is null)
        {
            result = new() { ConvocatoriaEtapaId = stage.Id, CodigoInscripcion = registration.codigo, Decision = StageDecisions.Admitted,
                UsuarioEvaluadorId = userId, FechaResultado = DateTimeOffset.UtcNow, FechaActualizacion = DateTimeOffset.UtcNow };
            db.ResultadosEtapa.Add(result);
        }
        result.Acta ??= new() { NombreOriginal = "test.pdf", NombreAlmacenado = "test.pdf", TipoContenido = "application/pdf",
            Tamano = 21, HashSha256 = new string('0',64), UsuarioCargaId = userId, FechaCarga = DateTimeOffset.UtcNow };
        result.Acta.RutaRelativa = "test.pdf";
        await db.SaveChangesAsync();
        fixtureActs.Add((profile, result.Acta.Id));
        var evaluation = new ConvocatoriaApiServices.Models.Evaluacion_Competencia { codigo_inscripcion = registration.codigo,
            codigo_perfil = profile, identificacion_evaluador = "QA-" + Guid.NewGuid().ToString("N")[..12], nombre_evaluador = "QA",
            observacion = "QA", fecha_creacion = DateTimeOffset.UtcNow, fecha_actualizacion = DateTimeOffset.UtcNow };
        db.Evaluacion_Competencia.Add(evaluation); await db.SaveChangesAsync();
        var academicAct = new EvaluacionCompetenciaActa { EvaluacionId = evaluation.id!.Value, NombreOriginal = "test.pdf", NombreAlmacenado = "test.pdf",
            RutaRelativa = "test.pdf", TipoContenido = "application/pdf", Tamano = 21, HashSha256 = new byte[32], UsuarioCargaId = userId, FechaCarga = DateTimeOffset.UtcNow };
        db.EvaluacionesCompetenciaActa.Add(academicAct); await db.SaveChangesAsync();
        fixtureActs.Add((profile, -academicAct.Id));
        var psychologicalStage = await db.ConvocatoriasEtapa.SingleAsync(s => s.CodigoConvocatoria == callCode && s.CodigoTipoEtapa == StageCodes.PsychologicalTest);
        var psychologicalResult = await db.ResultadosEtapa.SingleOrDefaultAsync(r => r.ConvocatoriaEtapaId == psychologicalStage.Id && r.CodigoInscripcion == registration.codigo);
        if (psychologicalResult is null) {
            psychologicalResult = new() { ConvocatoriaEtapaId = psychologicalStage.Id, CodigoInscripcion = registration.codigo,
                UsuarioEvaluadorId = userId, FechaResultado = DateTimeOffset.UtcNow, FechaActualizacion = DateTimeOffset.UtcNow };
            db.ResultadosEtapa.Add(psychologicalResult);
        }
        psychologicalResult.Decision = StageDecisions.Admitted;
        var report = await db.Set<InformePsicologico>().SingleOrDefaultAsync(r => r.CodigoInscripcion == registration.codigo);
        if (report is null) { report = new() { CodigoInscripcion = registration.codigo }; db.Add(report); }
        report.NombreOriginal = "informe.pdf"; report.RutaRelativa = "test.pdf"; report.Tamano = 21;
        report.HashSha256 = new string('0',64); report.UsuarioCargaId = userId; report.FechaCarga = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }
    var global = (await Service(RoleNames.ComiteCentral).GetDashboardAsync(callCode, default))!;
    Check(global.Stages.Count == 5, "All five stages required");
    Check(global.Stages.Single(s => s.StageCode == StageCodes.PsychologicalTest).IndividualActs.Count(r => r.PsychologicalReportFileName == "informe.pdf") >= 2, "Central report column missing");
    var psychological = (IPsychologicalTestService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults.PsychologicalTestService", true)!,
        db, Options.Create(new StageDocumentOptions { ResultActsDirectory = directory }))!;
    foreach (var role in new[] { RoleNames.ComiteCentral, RoleNames.Evaluador })
    foreach (var commissionId in commissionIds.Cast<int?>().Append(null))
    {
        var scope = Scope(role, commissionId);
        var reportController = new ConvocatoriaApiServices.Controllers.ConsolidatedActsController(Service(role, commissionId));
        foreach (var registration in registrations.Take(2)) {
            var response = await reportController.DownloadPsychologicalReport(registration.codigo, scope, psychological, default);
            Check((response is Microsoft.AspNetCore.Mvc.FileStreamResult) == scope.CanAccessRegistration(registration.codigo), "Psychological download escaped scope");
            if (response is Microsoft.AspNetCore.Mvc.FileStreamResult file) file.FileStream.Dispose();
            else Check(response is Microsoft.AspNetCore.Mvc.ForbidResult, "Expected forbidden report");
        }
    }
    var allowedDownloads = 0; var deniedDownloads = 0;
    foreach (var commissionId in commissionIds.Cast<int?>().Append(null).Append(-999))
    {
        var service = Service(RoleNames.Evaluador, commissionId);
        var allowed = profiles.Where(p => p.id_comision == commissionId).Select(p => p.perfil).ToHashSet();
        var dashboard = (await service.GetDashboardAsync(callCode, default))!;
        Check(dashboard.Stages.Count == 5, "Unit stage missing");
        foreach (var unitStage in dashboard.Stages)
        {
            var central = global.Stages.Single(s => s.StageCode == unitStage.StageCode);
            var expected = central.IndividualActs.Where(r => allowed.Contains(r.ProfileCode)).ToArray();
            Check(unitStage.IndividualActs.Select(r => r.RegistrationCode).Order().SequenceEqual(expected.Select(r => r.RegistrationCode).Order()), "Cross-profile disclosure or missing rows");
            Check(unitStage.IndividualActs.All(r => r.PsychologicalReportFileName == expected.Single(e => e.RegistrationCode == r.RegistrationCode).PsychologicalReportFileName), "Report metadata differs within scope");
            Check(unitStage.LatestVersion is null && !unitStage.FormatAvailable, "Institutional act metadata leaked");
            Check(unitStage.ResultCount == expected.Count(r => r.Decision != "PENDIENTE"), "Result count leaks global totals");
            var previous = unitStage.StageCode switch { StageCodes.PsychologicalTest => StageCodes.MinimumRequirements, StageCodes.ResumeEvaluation => StageCodes.PsychologicalTest, StageCodes.AcademicCompetencies => StageCodes.ResumeEvaluation, _ => null };
            var expectedApplicable = unitStage.StageCode == StageCodes.MinimumRequirements ? registrations.Count(r => allowed.Contains(r.codigo_perfil))
                : unitStage.StageCode == StageCodes.FinalResults ? expected.Length
                : global.Stages.Single(s => s.StageCode == previous).IndividualActs.Count(r => allowed.Contains(r.ProfileCode) && r.Decision == StageDecisions.Admitted);
            Check(unitStage.ApplicableCount == expectedApplicable && unitStage.PendingCount == Math.Max(0, expectedApplicable - unitStage.ResultCount), "Applicable/pending count is not scoped");
        }
        foreach (var act in fixtureActs)
        {
            var download = await service.GetIndividualActAsync(act.Id, default);
            Check((download is not null) == allowed.Contains(act.Profile), "Direct act download escaped profile scope");
            if (download is not null) { allowedDownloads++; download.Content.Dispose(); } else deniedDownloads++;
        }
        Check(await service.GenerateAsync(stage.Id, userId, default) is null, "Unit generated consolidated act");
        Check(await service.GetSignedAsync(stage.Id, default) is null, "Unit downloaded consolidated act");
        Check(!(await service.UploadSignedAsync(stage.Id, new PdfUpload("test.pdf", "application/pdf", 0, Stream.Null), userId, default)).Succeeded, "Unit uploaded consolidated act");
    }
    Check(allowedDownloads > 0 && deniedDownloads > 0, "Both allowed and denied downloads must be tested");
    var controller = typeof(ConvocatoriaApiServices.Controllers.ConsolidatedActsController);
    Check(controller.GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',').Contains(RoleNames.Evaluador), "Evaluator cannot read controller");
    foreach (var method in new[] { "Generate", "UploadSigned", "DownloadSigned" })
        Check(controller.GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Roles == "ADMINISTRADOR,COMITE_CENTRAL", "Management endpoint not protected");
    Console.WriteLine("OK: five stages; two commissions; scoped rows/counts; unassigned commission; allowed/denied individual and evaluator act downloads; consolidated actions blocked.");
}
finally
{
    await transaction.RollbackAsync();
    File.Delete(Path.Combine(directory, "test.pdf")); Directory.Delete(directory);
    Console.WriteLine("All fixture changes rolled back.");
}
