using System.Reflection;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaApiServices.Controllers;
using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Ef_Postgres_Db") ?? throw new Exception("Local database required");
Check(new NpgsqlConnectionStringBuilder(connection).Host is "localhost" or "127.0.0.1" or "::1", "Local database only");
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
await using var tx = await db.Database.BeginTransactionAsync();
try
{
    var stage = await db.ConvocatoriasEtapa.Include(s => s.RubricaCompetencia).ThenInclude(r => r!.Items)
        .FirstAsync(s => s.CodigoTipoEtapa == StageCodes.AcademicCompetencies && s.RubricaCompetencia != null);
    stage.Activa = true;
    stage.FechaInicio = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
    stage.FechaFin = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    var registration = await db.Inscripcion_Convocatorias.FirstAsync(r => r.codigo_convocatoria == stage.CodigoConvocatoria
        && !db.Evaluacion_Competencia.Any(e => e.codigo_inscripcion == r.codigo));
    var userId = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM public.usuario LIMIT 1").SingleAsync();
    var service = (IAcademicCompetencyService)Activator.CreateInstance(
        Assembly.Load("Convocatoria.Infrastructure").GetType("Convocatoria.Infrastructure.StageResults.AcademicCompetencyService", true)!,
        db, Options.Create(new StageDocumentOptions()))!;
    await db.SaveChangesAsync();
    async Task<bool> Consolidate() => (await service.ConsolidateAsync(registration.codigo, userId, default)).Succeeded;
    async Task<Evaluacion_Competencia> Add(int score, string id)
    {
        var evaluation = new Evaluacion_Competencia {
            codigo_inscripcion = registration.codigo, codigo_perfil = registration.codigo_perfil,
            identificacion_evaluador = id, nombre_evaluador = "Evaluador de prueba", observacion = "",
            total = score, rubrica_id = stage.RubricaCompetencia!.Id, usuario_evaluador_id = userId,
            fecha_creacion = DateTimeOffset.UtcNow, fecha_actualizacion = DateTimeOffset.UtcNow,
            Detalle_Evaluacion = stage.RubricaCompetencia.Items.Select(i => new Detalle_Evaluacion {
                rubrica_item_id = i.Id, calificacionObtenida = score, calificacionPonderada = score * i.Peso / 100
            }).ToList()
        };
        db.Evaluacion_Competencia.Add(evaluation); await db.SaveChangesAsync(); return evaluation;
    }
    Check(!await Consolidate(), "Zero evaluations accepted");
    await Add(80, "QA-ONE");
    Check(!await Consolidate(), "One evaluation accepted");
    var second = await Add(60, "QA-TWO");
    Check(await Consolidate(), "Two complete evaluations without individual acts rejected");
    var consolidated = await db.Evaluacion_Competencia_Consolidado.SingleAsync(e => e.codigo_inscripcion == registration.codigo);
    Check(consolidated.total_ponderado == 70 && consolidated.cantidad_evaluadores == 2, "Wrong average/count for two");
    var detail = second.Detalle_Evaluacion.First();
    var itemId = detail.rubrica_item_id; detail.rubrica_item_id = null;
    await db.SaveChangesAsync();
    Check(!await Consolidate(), "Incomplete rubric accepted");
    detail.rubrica_item_id = itemId; await db.SaveChangesAsync();
    await Add(100, "QA-THREE");
    Check(await Consolidate(), "Three complete evaluations without acts rejected");
    Check(consolidated.total_ponderado == 80 && consolidated.cantidad_evaluadores == 3, "Wrong average/count for three");
    stage.Activa = false; await db.SaveChangesAsync();
    Check(!await Consolidate(), "Closed stage accepted");
    Check(typeof(CompetenciasAcademicasController).GetMethod("GeneratePdf") is null
        && typeof(CompetenciasAcademicasController).GetMethod("UploadSignedAct") is null,
        "Individual act endpoints still exposed");
    Check(typeof(CompetenciasAcademicasController).GetMethod("GenerateConsolidatedPdf") is not null,
        "Consolidated act endpoint removed");
    Console.WriteLine("OK: minimum two, unsigned evaluations, averages for two/three, incomplete rubric, closed stage and act endpoints.");
}
finally { await tx.RollbackAsync(); Console.WriteLine("All test data rolled back."); }
