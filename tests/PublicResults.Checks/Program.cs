using System.Reflection;
using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Ef_Postgres_Db")
    ?? throw new Exception("Configure ConnectionStrings__Ef_Postgres_Db for a local test database.");
if (new NpgsqlConnectionStringBuilder(connection).Host is not ("localhost" or "127.0.0.1" or "::1"))
    throw new Exception("Only a local database is allowed.");
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
if (args.Contains("--migrate"))
    await db.Database.ExecuteSqlRawAsync(File.ReadAllText("database/public_final_results_snapshot_migration.sql"));
await using var tx = await db.Database.BeginTransactionAsync();
try
{
    void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    var stage = await db.ConvocatoriasEtapa.FirstAsync(s => s.CodigoTipoEtapa == StageCodes.AcademicCompetencies
        && s.RubricaCompetenciaId != null && db.ConvocatoriasEtapa.Any(f => f.CodigoConvocatoria == s.CodigoConvocatoria && f.CodigoTipoEtapa == StageCodes.FinalResults));
    var registration = await db.Inscripcion_Convocatorias.FirstAsync(r => r.codigo_convocatoria == stage.CodigoConvocatoria);
    var code = registration.codigo;
    var stages = await db.ConvocatoriasEtapa.Where(s => s.CodigoConvocatoria == stage.CodigoConvocatoria).ToDictionaryAsync(s => s.CodigoTipoEtapa);
    var userId = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM public.usuario LIMIT 1").SingleAsync();
    var now = DateTimeOffset.UtcNow;
    var options = Options.Create(new StageDocumentOptions());
    var assembly = Assembly.Load("Convocatoria.Infrastructure");
    var service = (IPublicResultsService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults.PublicResultsService", true)!, db, options)!;
    var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() };
    accessor.HttpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
        [new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "ADMINISTRADOR")], "test"));
    var scope = Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.Authorization.CommissionScopeService", true)!, accessor, db)!;
    var consolidated = (IConsolidatedActService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults.ConsolidatedActService", true)!, db, options, scope)!;
    var publication = (IStagePublicationService)Activator.CreateInstance(assembly.GetType("Convocatoria.Infrastructure.StageResults.StagePublicationService", true)!, db, null, options, consolidated)!;
    async Task<ResultadoEtapa> SetResult(string stageCode, decimal? score)
    {
        var stageId = stages[stageCode].Id;
        var result = await db.ResultadosEtapa.Include(r => r.Rectificacion).SingleOrDefaultAsync(r => r.CodigoInscripcion == code && r.ConvocatoriaEtapaId == stageId);
        if (result is null) { result = new() { CodigoInscripcion = code, ConvocatoriaEtapaId = stageId, UsuarioEvaluadorId = userId, FechaResultado = now }; db.ResultadosEtapa.Add(result); }
        result.Decision = StageDecisions.Admitted; result.Puntaje = score; result.FechaActualizacion = now; result.Justificacion = "Resultado de prueba";
        if (result.Rectificacion is not null) { result.Rectificacion.DecisionNueva = StageDecisions.Admitted; result.Rectificacion.PuntajeNuevo = score; }
        return result;
    }
    await SetResult(StageCodes.MinimumRequirements, null);
    await SetResult(StageCodes.ResumeEvaluation, 80);
    var rubric = await db.RubricasCompetenciaAcademica.Include(r => r.Items).SingleAsync(r => r.Id == stage.RubricaCompetenciaId);
    var evaluations = await db.Evaluacion_Competencia.Where(e => e.codigo_inscripcion == code).ToListAsync();
    while (evaluations.Count < 2)
    {
        var evaluation = new Evaluacion_Competencia { codigo_inscripcion = code, codigo_perfil = registration.codigo_perfil,
            identificacion_evaluador = $"QA-{Guid.NewGuid():N}"[..19], nombre_evaluador = "PRIVATE_EVALUATOR", observacion = "PRIVATE_NOTE",
            fecha_creacion = now, fecha_actualizacion = now, usuario_evaluador_id = userId, rubrica_id = rubric.Id };
        db.Evaluacion_Competencia.Add(evaluation); evaluations.Add(evaluation);
    }
    await db.SaveChangesAsync();
    await db.Detalle_Evaluacion.Where(d => d.Evaluacion_Competencia.codigo_inscripcion == code).ExecuteDeleteAsync();
    for (int i = 0; i < evaluations.Count; i++)
    {
        var evaluation = evaluations[i]; var score = i % 2 == 0 ? 70 : 100;
        evaluation.total = score; evaluation.rubrica_id = rubric.Id;
        foreach (var item in rubric.Items)
            db.Detalle_Evaluacion.Add(new() { id_evaluacionCompetencia = evaluation.id, rubrica_item_id = item.Id,
                calificacionObtenida = score, calificacionPonderada = score * item.Peso / 100 });
    }
    var total = Math.Round(evaluations.Average(e => e.total), 4, MidpointRounding.AwayFromZero);
    var academicResult = await SetResult(StageCodes.AcademicCompetencies, total);
    var consolidation = await db.Evaluacion_Competencia_Consolidado.SingleOrDefaultAsync(c => c.codigo_inscripcion == code);
    if (consolidation is null) { consolidation = new() { codigo_inscripcion = code, codigo_perfil = registration.codigo_perfil }; db.Evaluacion_Competencia_Consolidado.Add(consolidation); }
    consolidation.total_ponderado = total; consolidation.admitido = true; consolidation.cantidad_evaluadores = evaluations.Count;
    consolidation.vigente = true; consolidation.fecha_consolidacion = now; consolidation.usuario_consolidacion_id = userId;
    var types = await db.Tipo_DocumentoMinimo.Where(t => t.activo).OrderBy(t => t.orden).Take(3).ToListAsync();
    Check(types.Count == 3, "Three minimum requirement types required for fixture");
    for (int i = 0; i < types.Count; i++)
    {
        var item = await db.Inscripcion_DocumentoMinimo.FirstOrDefaultAsync(d => d.codigo_inscripcion == code && d.codigo_documento == types[i].codigo_documento);
        if (item is null) { item = new() { codigo_inscripcion = code, codigo_documento = types[i].codigo_documento }; db.Inscripcion_DocumentoMinimo.Add(item); }
        item.cumple = i == 2 ? null : i == 0; item.cumplido = i == 0; item.no_cumplido = i == 1; item.no_aplica = i == 2;
        item.observacion = $"Observación {i}";
    }
    foreach (var s in stages.Values) s.ResultadosPublicados = false;
    await db.SaveChangesAsync();
    var dashboard = (await service.GetDashboardAsync(code, default))!;
    Check(dashboard.Stages.Any(s => s.StageCode == StageCodes.FinalResults && s.Order == 5), "Fifth tab missing");
    Check(dashboard.Stages.All(s => s.Score is null && s.Decision is null && s.AcademicBreakdown is null && s.MinimumRequirements is null && s.FinalResult is null), "Unpublished data leaked");
    foreach (var s in stages.Values) { s.ResultadosPublicados = true; s.FechaPublicacion = now; }
    await db.SaveChangesAsync();
    var finalStage = stages[StageCodes.FinalResults];
    await db.DocumentosPublicacionEtapa.Where(d => d.ConvocatoriaEtapaId == finalStage.Id).ExecuteUpdateAsync(s => s.SetProperty(d => d.Activo, false));
    var finalRows = await consolidated.GetFinalResultsAsync(stage.CodigoConvocatoria, default);
    var frozen = finalRows[code];
    var document = new DocumentoPublicacionEtapa { ConvocatoriaEtapaId = finalStage.Id, NombreOriginal = "QA.pdf", NombreAlmacenado = "QA.pdf", RutaRelativa = "QA.pdf",
        TipoContenido = "application/pdf", Tamano = 1, HashSha256 = new string('0', 64), Activo = true, UsuarioCargaId = userId, FechaCarga = now,
        Version = 1 + (await db.DocumentosPublicacionEtapa.Where(d => d.ConvocatoriaEtapaId == finalStage.Id).MaxAsync(d => (int?)d.Version) ?? 0),
        ResultadosFinalesJson = JsonSerializer.Serialize(finalRows) };
    db.DocumentosPublicacionEtapa.Add(document); await db.SaveChangesAsync();
    dashboard = (await service.GetDashboardAsync(code, default))!;
    var minimum = dashboard.Stages.Single(s => s.StageCode == StageCodes.MinimumRequirements).MinimumRequirements!;
    foreach (var (type, index) in types.Select((t, i) => (t, i)))
        Check(minimum.Single(r => r.Code == type.codigo_documento).Outcome == new[] { "CUMPLE", "NO_CUMPLE", "NO_APLICA" }[index], "Minimum requirement mapping failed");
    var academic = dashboard.Stages.Single(s => s.StageCode == StageCodes.AcademicCompetencies);
    Check(academic.AcademicBreakdown?.Items.Count == rubric.Items.Count && academic.AcademicBreakdown.Items.All(i => i.AverageScore == Math.Round(evaluations.Average(e => e.total), 4)), "Academic averages incorrect");
    Check(!JsonSerializer.Serialize(dashboard).Contains("PRIVATE_"), "Evaluator information leaked");
    Check(dashboard.Stages.Single(s => s.StageCode == StageCodes.FinalResults).FinalResult == frozen, "Published final snapshot differs");
    Check(!(await publication.GetStagesAsync(stage.CodigoConvocatoria, default)).Single(s => s.StageCode == StageCodes.FinalResults).ConsolidatedDocumentNeedsUpdate, "Fresh final document marked stale");
    await SetResult(StageCodes.ResumeEvaluation, 90); await db.SaveChangesAsync();
    Check((await consolidated.GetFinalResultsAsync(stage.CodigoConvocatoria, default))[code] != frozen, "Changed source did not change current calculation");
    Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.FinalResults).FinalResult == frozen, "Published snapshot changed after source edit");
    Check((await publication.GetStagesAsync(stage.CodigoConvocatoria, default)).Single(s => s.StageCode == StageCodes.FinalResults).ConsolidatedDocumentNeedsUpdate, "Stale publication not flagged");
    if (academicResult.Rectificacion is null)
    {
        var claim = await db.Reclamaciones.SingleOrDefaultAsync(c => c.CodigoInscripcion == code && c.ConvocatoriaEtapaId == stage.Id);
        if (claim is null)
        {
            claim = new() { CodigoInscripcion = code, ConvocatoriaEtapaId = stage.Id,
                Radicado = $"QA-{Guid.NewGuid():N}"[..19], Argumentacion = "Reclamación de prueba", Estado = ClaimStatuses.Filed,
                FechaRadicacion = now, FechaActualizacion = now };
            db.Reclamaciones.Add(claim); await db.SaveChangesAsync();
        }
        academicResult.Rectificacion = new() { ResultadoEtapaId = academicResult.Id, ReclamacionId = claim.Id,
            DecisionOriginal = StageDecisions.Admitted, PuntajeOriginal = total,
            UsuarioRectificacionId = userId, FechaRectificacion = now };
    }
    academicResult.Rectificacion.DecisionNueva = StageDecisions.Admitted;
    academicResult.Rectificacion.PuntajeNuevo = 95;
    academicResult.Rectificacion.ObservacionRectificacion = "Puntaje rectificado";
    await db.SaveChangesAsync();
    academic = (await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.AcademicCompetencies);
    Check(academic.Score == 95 && academic.CorrectedByClaim && academic.AcademicBreakdown?.OriginalTotalScore == total, "Corrected score must preserve original breakdown");
    Check((await consolidated.GetFinalResultsAsync(stage.CodigoConvocatoria, default))[code].AcademicScore == 95, "Final calculation ignored correction");
    Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.FinalResults).FinalResult == frozen, "Correction changed published snapshot");
    foreach (var stageCode in new[] { StageCodes.ResumeEvaluation, StageCodes.AcademicCompetencies })
    {
        await SetResult(stageCode, 69.9999m); await db.SaveChangesAsync();
        var failedStage = (await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == stageCode);
        Check(failedStage.ContinuationMessage == "No continúa en el concurso.", "Eliminatory message missing");
        Check((await consolidated.GetFinalResultsAsync(stage.CodigoConvocatoria, default))[code].Decision == "NO_ELEGIBLE", "High score compensated failed stage");
        stages[stageCode].ResultadosPublicados = false; await db.SaveChangesAsync();
        Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == stageCode).ContinuationMessage is null, "Unpublished failure leaked");
        stages[stageCode].ResultadosPublicados = true;
        await SetResult(stageCode, 70); await db.SaveChangesAsync();
        Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == stageCode).ContinuationMessage is null, "Exactly 70 rejected");
        await SetResult(stageCode, 95); await db.SaveChangesAsync();
    }
    Check((await service.GetDashboardAsync(code, default))!.Stages.Where(s => s.StageCode != StageCodes.ResumeEvaluation && s.StageCode != StageCodes.AcademicCompetencies).All(s => s.ContinuationMessage is null), "Message added to unrelated stages");
    consolidation.vigente = false; await db.SaveChangesAsync();
    academic = (await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.AcademicCompetencies);
    Check(academic.AcademicBreakdown is null && academic.Score is null, "Stale consolidation disclosed");
    document.ResultadosFinalesJson = null; await db.SaveChangesAsync();
    Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.FinalResults).FinalResult is null, "Legacy PDF must not use live scores");
    document.ResultadosFinalesJson = JsonSerializer.Serialize(finalRows); finalStage.ResultadosPublicados = false; await db.SaveChangesAsync();
    Check((await service.GetDashboardAsync(code, default))!.Stages.Single(s => s.StageCode == StageCodes.FinalResults).FinalResult is null, "Withdrawn final result leaked");
    Console.WriteLine("OK: publication gates, minimum requirements, aggregate competencies, fifth tab, frozen final snapshot, corrections, stale warning, legacy PDF and withdrawal.");
}
finally { await tx.RollbackAsync(); Console.WriteLine("All test data rolled back; no results published."); }
