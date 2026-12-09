using System.Security.Cryptography;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class AcademicCompetencyService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options) : IAcademicCompetencyService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<AcademicCompetencyDashboardDto?> GetDashboardAsync(
        int callCode,
        string? profileCode,
        int? commissionId,
        CancellationToken cancellationToken)
    {
        var call = await context.Convocatorias.AsNoTracking()
            .Where(item => item.codigo == callCode)
            .Select(item => new { item.codigo, item.nombre })
            .SingleOrDefaultAsync(cancellationToken);
        if (call is null)
        {
            return null;
        }

        var stages = await context.ConvocatoriasEtapa.AsNoTracking()
            .Where(item => item.CodigoConvocatoria == callCode
                && (item.CodigoTipoEtapa == StageCodes.ResumeEvaluation
                    || item.CodigoTipoEtapa == StageCodes.AcademicCompetencies))
            .ToArrayAsync(cancellationToken);
        var resumeStageId = stages.Where(item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation)
            .Select(item => item.Id).SingleOrDefault();
        var stage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.AcademicCompetencies);
        if (resumeStageId == 0 || stage?.RubricaCompetenciaId is null)
        {
            return null;
        }

        var admittedCodes = context.ResultadosEtapa.AsNoTracking()
            .Where(item => item.ConvocatoriaEtapaId == resumeStageId
                && (item.Rectificacion != null ? item.Rectificacion.DecisionNueva : item.Decision)
                    == StageDecisions.Admitted)
            .Select(item => item.CodigoInscripcion);
        var query =
            from registration in context.Inscripcion_Convocatorias.AsNoTracking()
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            join profile in context.Perfiles.AsNoTracking()
                on registration.codigo_perfil equals profile.codigo
            where registration.codigo_convocatoria == callCode
                && admittedCodes.Contains(registration.codigo)
                && (!commissionId.HasValue || context.FacultadPerfil.Any(location =>
                    location.id_comision == commissionId.Value
                    && location.perfil == registration.codigo_perfil))
            orderby profile.codigo, participant.apellidos, participant.nombres
            select new
            {
                RegistrationCode = registration.codigo,
                Identification = participant.identificacion,
                FirstNames = participant.nombres,
                LastNames = participant.apellidos,
                ProfileCode = profile.codigo,
                ProfileName = profile.nombre
            };
        var applicants = await query.ToArrayAsync(cancellationToken);
        var codes = applicants.Select(item => item.RegistrationCode).ToArray();
        var counts = codes.Length == 0
            ? new Dictionary<string, int>()
            : await context.Evaluacion_Competencia.AsNoTracking()
                .Where(item => codes.Contains(item.codigo_inscripcion))
                .GroupBy(item => item.codigo_inscripcion)
                .ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        var consolidated = codes.Length == 0
            ? new Dictionary<string, Evaluacion_Competencia_Consolidado>()
            : await context.Evaluacion_Competencia_Consolidado.AsNoTracking()
                .Where(item => codes.Contains(item.codigo_inscripcion))
                .ToDictionaryAsync(item => item.codigo_inscripcion, cancellationToken);

        // ResultadoEtapa se utiliza para filtrar y obtener el código, pero no se carga como
        // navegación al materializar RectificacionResultadoEtapa. Proyectar todos los valores
        // requeridos en SQL evita acceder después a una navegación nula en memoria.
        var corrections = await context.RectificacionesResultadoEtapa.AsNoTracking()
            .Where(item => item.ResultadoEtapa.ConvocatoriaEtapaId == stage.Id)
            .Select(item => new
            {
                RegistrationCode = item.ResultadoEtapa.CodigoInscripcion,
                item.PuntajeNuevo,
                item.DecisionNueva
            })
            .ToDictionaryAsync(item => item.RegistrationCode, cancellationToken);
        var profiles = applicants.GroupBy(item => item.ProfileCode)
            .Select(group => new AcademicCompetencyProfileDto(group.Key, group.First().ProfileName))
            .OrderBy(item => item.Code).ToArray();
        var normalizedProfile = string.IsNullOrWhiteSpace(profileCode) ? null : profileCode.Trim();
        var filtered = normalizedProfile is null
            ? applicants
            : applicants.Where(item => item.ProfileCode == normalizedProfile).ToArray();
        var applicantDtos = filtered.Select(item =>
        {
            consolidated.TryGetValue(item.RegistrationCode, out var result);
            corrections.TryGetValue(item.RegistrationCode, out var correction);
            return new AcademicCompetencyApplicantDto(
                item.RegistrationCode,
                item.Identification,
                item.FirstNames,
                item.LastNames,
                item.ProfileCode,
                item.ProfileName,
                counts.GetValueOrDefault(item.RegistrationCode),
                result is not null,
                result?.vigente == true,
                correction?.PuntajeNuevo ?? result?.total_ponderado,
                correction?.DecisionNueva ?? (result is null ? null : result.admitido ? StageDecisions.Admitted : StageDecisions.NotAdmitted));
        }).ToArray();

        return new AcademicCompetencyDashboardDto(
            call.codigo, call.nombre, normalizedProfile, BuildAvailability(stage), profiles, applicantDtos);
    }

    public async Task<AcademicCompetencyWorkspaceDto?> GetWorkspaceAsync(
        string registrationCode,
        int? commissionId,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var registration = await context.Inscripcion_Convocatorias.AsNoTracking()
            .Where(item => item.codigo == code)
            .Select(item => new
            {
                item.codigo,
                item.codigo_convocatoria,
                item.codigo_perfil,
                item.identificacion_participante
            }).SingleOrDefaultAsync(cancellationToken);
        if (registration is null
            || commissionId.HasValue && !await context.FacultadPerfil.AsNoTracking().AnyAsync(
                item => item.id_comision == commissionId.Value && item.perfil == registration.codigo_perfil,
                cancellationToken))
        {
            return null;
        }

        var stages = await context.ConvocatoriasEtapa.AsNoTracking()
            .Where(item => item.CodigoConvocatoria == registration.codigo_convocatoria
                && (item.CodigoTipoEtapa == StageCodes.ResumeEvaluation
                    || item.CodigoTipoEtapa == StageCodes.AcademicCompetencies))
            .ToArrayAsync(cancellationToken);
        var resumeStageId = stages.Where(item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation)
            .Select(item => item.Id).SingleOrDefault();
        var stage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.AcademicCompetencies);
        if (resumeStageId == 0 || stage?.RubricaCompetenciaId is null
            || !await IsAdmittedAsync(resumeStageId, code, cancellationToken))
        {
            return null;
        }

        var rubric = await LoadRubricAsync(stage.RubricaCompetenciaId.Value, cancellationToken);
        if (rubric is null)
        {
            return null;
        }

        var participant = await context.Participantes.AsNoTracking()
            .Where(item => item.identificacion == registration.identificacion_participante)
            .Select(item => new { item.identificacion, item.nombres, item.apellidos })
            .SingleAsync(cancellationToken);
        var callName = await context.Convocatorias.AsNoTracking()
            .Where(item => item.codigo == registration.codigo_convocatoria)
            .Select(item => item.nombre).SingleAsync(cancellationToken);
        var locationQuery = context.FacultadPerfil.AsNoTracking()
            .Where(item => item.perfil == registration.codigo_perfil);
        if (commissionId.HasValue)
        {
            locationQuery = locationQuery.Where(item => item.id_comision == commissionId.Value);
        }
        var location = await locationQuery.OrderBy(item => item.id)
            .Select(item => new { item.facultad, item.programa })
            .FirstOrDefaultAsync(cancellationToken);
        var evaluationEntities = await context.Evaluacion_Competencia.AsNoTracking()
            .Include(item => item.Acta)
            .Where(item => item.codigo_inscripcion == code)
            .OrderBy(item => item.nombre_evaluador)
            .ToArrayAsync(cancellationToken);
        var evaluations = evaluationEntities
            .Select(item => ToSummary(item, rubric.PuntajeMinimo))
            .ToArray();
        var consolidation = await LoadConsolidationAsync(code, rubric, cancellationToken);
        var hasCorrection = await context.RectificacionesResultadoEtapa.AsNoTracking().AnyAsync(x =>
            x.ResultadoEtapa.CodigoInscripcion == code && x.ResultadoEtapa.ConvocatoriaEtapaId == stage.Id, cancellationToken);

        return new AcademicCompetencyWorkspaceDto(
            registration.codigo_convocatoria,
            callName,
            code,
            participant.identificacion,
            $"{participant.nombres} {participant.apellidos}".Trim(),
            location?.facultad ?? string.Empty,
            location?.programa ?? string.Empty,
            registration.codigo_perfil,
            ToDto(rubric),
            evaluations,
            consolidation,
            hasCorrection ? BuildAvailability(stage) with { CanWrite = false, Message = "Resultado rectificado por reclamación." } : BuildAvailability(stage));
    }

    public async Task<AcademicCompetencyEvaluationDto?> GetEvaluationAsync(
        string registrationCode,
        string evaluatorIdentification,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var evaluatorId = NormalizeEvaluatorId(evaluatorIdentification);
        var evaluation = await context.Evaluacion_Competencia.AsNoTracking()
            .Include(item => item.Acta)
            .Include(item => item.Detalle_Evaluacion).ThenInclude(item => item.RubricaItem)
            .Include(item => item.Rubrica).ThenInclude(item => item!.Items)
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code
                && item.identificacion_evaluador.ToUpper() == evaluatorId,
                cancellationToken);
        if (evaluation?.Rubrica is null)
        {
            return null;
        }

        var selections = evaluation.Detalle_Evaluacion
            .Where(item => item.RubricaItem is not null)
            .OrderBy(item => item.RubricaItem!.Orden)
            .Select(item => new AcademicCompetencySelectionDto(
                item.RubricaItem!.Codigo,
                LevelCode(item.calificacionObtenida, item.RubricaItem),
                item.calificacionObtenida,
                item.calificacionPonderada)).ToArray();
        return new AcademicCompetencyEvaluationDto(
            evaluation.id!.Value,
            evaluation.identificacion_evaluador,
            evaluation.nombre_evaluador,
            evaluation.observacion,
            selections,
            evaluation.total,
            Decision(evaluation.total, evaluation.Rubrica.PuntajeMinimo),
            ToAct(evaluation.Acta),
            evaluation.fecha_actualizacion);
    }

    public async Task<StageOperationResult> SaveEvaluationAsync(
        SaveAcademicCompetencyEvaluationCommand command,
        CancellationToken cancellationToken)
    {
        if (await context.RectificacionesResultadoEtapa.AnyAsync(x =>
            x.ResultadoEtapa.CodigoInscripcion == command.RegistrationCode.Trim().ToUpper()
            && x.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.AcademicCompetencies, cancellationToken))
            return StageOperationResult.Failure("La evaluación ya tiene una rectificación vigente por reclamación.");

        var code = NormalizeCode(command.RegistrationCode);
        var evaluatorId = NormalizeEvaluatorId(command.EvaluatorIdentification);
        var evaluatorName = command.EvaluatorName?.Trim() ?? string.Empty;
        if (evaluatorId.Length is < 3 or > 30 || evaluatorName.Length is < 3 or > 150)
        {
            return StageOperationResult.Failure("Debe indicar la identificación y el nombre completo del evaluador.");
        }

        var registration = await context.Inscripcion_Convocatorias.AsNoTracking()
            .Where(item => item.codigo == code)
            .Select(item => new { item.codigo_convocatoria, item.codigo_perfil })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No se encontró la inscripción indicada.");
        }
        var stages = await context.ConvocatoriasEtapa
            .Where(item => item.CodigoConvocatoria == registration.codigo_convocatoria
                && (item.CodigoTipoEtapa == StageCodes.ResumeEvaluation
                    || item.CodigoTipoEtapa == StageCodes.AcademicCompetencies))
            .ToArrayAsync(cancellationToken);
        var resumeStageId = stages.Where(item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation)
            .Select(item => item.Id).SingleOrDefault();
        var stage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.AcademicCompetencies);
        if (resumeStageId == 0 || stage?.RubricaCompetenciaId is null)
        {
            return StageOperationResult.Failure("La etapa de competencias académicas no está configurada.");
        }
        var availability = BuildAvailability(stage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(availability.Message!);
        }
        if (!await IsAdmittedAsync(resumeStageId, code, cancellationToken))
        {
            return StageOperationResult.Failure("El aspirante no fue admitido en la etapa de hoja de vida.");
        }

        var rubric = await LoadRubricAsync(stage.RubricaCompetenciaId.Value, cancellationToken);
        if (rubric is null)
        {
            return StageOperationResult.Failure("No se encontró la rúbrica configurada para la etapa.");
        }
        var calculation = Calculate(rubric, command.Selections ?? []);
        if (!calculation.Succeeded)
        {
            return StageOperationResult.Failure(calculation.Error!);
        }

        var evaluation = await context.Evaluacion_Competencia
            .Include(item => item.Detalle_Evaluacion)
            .Include(item => item.Acta)
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code
                && item.identificacion_evaluador.ToUpper() == evaluatorId,
                cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var changed = evaluation is null || HasChanged(evaluation, evaluatorName, command.Observation, calculation.Details!);
        var invalidatedActPaths = new List<string>();
        if (evaluation is null)
        {
            evaluation = new Evaluacion_Competencia
            {
                codigo_inscripcion = code,
                identificacion_evaluador = evaluatorId,
                fecha_creacion = now
            };
            context.Evaluacion_Competencia.Add(evaluation);
        }
        else
        {
            context.Detalle_Evaluacion.RemoveRange(evaluation.Detalle_Evaluacion);
            if (changed && evaluation.Acta is not null)
            {
                invalidatedActPaths.Add(ResolveActPath(evaluation.Acta.RutaRelativa));
                context.EvaluacionesCompetenciaActa.Remove(evaluation.Acta);
                evaluation.Acta = null;
            }
        }

        evaluation.nombre_evaluador = evaluatorName;
        evaluation.observacion = command.Observation?.Trim() ?? string.Empty;
        evaluation.codigo_perfil = registration.codigo_perfil;
        evaluation.rubrica_id = rubric.Id;
        evaluation.usuario_evaluador_id = command.UserId;
        evaluation.total = calculation.Total;
        evaluation.fecha_actualizacion = now;
        evaluation.Detalle_Evaluacion = calculation.Details!.Select(item => new Detalle_Evaluacion
        {
            rubrica_item_id = item.Item.Id,
            calificacionObtenida = item.Score,
            calificacionPonderada = item.WeightedScore
        }).ToList();

        if (changed)
        {
            var consolidated = await context.Evaluacion_Competencia_Consolidado
                .SingleOrDefaultAsync(item => item.codigo_inscripcion == code, cancellationToken);
            if (consolidated is not null)
            {
                consolidated.vigente = false;
                var result = await context.ResultadosEtapa
                    .Include(item => item.Acta)
                    .SingleOrDefaultAsync(item =>
                    item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == code,
                    cancellationToken);
                if (result is not null)
                {
                    if (result.Acta is not null)
                    {
                        var consolidatedActPath = ResolveActPath(result.Acta.RutaRelativa);
                        context.ResultadosEtapaActa.Remove(result.Acta);
                        result.Acta = null;
                        invalidatedActPaths.Add(consolidatedActPath);
                    }
                    result.Decision = null;
                    result.Puntaje = null;
                    result.Justificacion = "Resultado pendiente de reconsolidación.";
                    result.FechaActualizacion = now;
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        foreach (var invalidatedActPath in invalidatedActPaths)
        {
            TryDeleteFile(invalidatedActPath);
        }
        var message = $"Evaluación guardada. Puntaje: {calculation.Total:0.##}/100. Resultado: "
            + (calculation.Total >= rubric.PuntajeMinimo ? "APROBADO" : "NO APROBADO") + ".";
        if (invalidatedActPaths.Count > 0)
        {
            message += " El acta firmada anterior fue invalidada.";
        }
        if (changed && await context.Evaluacion_Competencia_Consolidado.AsNoTracking()
            .AnyAsync(item => item.codigo_inscripcion == code, cancellationToken))
        {
            message += " El resultado del aspirante debe consolidarse nuevamente.";
        }
        return StageOperationResult.Success(message);
    }

    public async Task<StageOperationResult> ConsolidateAsync(
        string registrationCode,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (await context.RectificacionesResultadoEtapa.AnyAsync(x =>
            x.ResultadoEtapa.CodigoInscripcion == registrationCode.Trim().ToUpper()
            && x.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.AcademicCompetencies, cancellationToken))
            return StageOperationResult.Failure("La evaluación ya tiene una rectificación vigente por reclamación.");

        var code = NormalizeCode(registrationCode);
        var registration = await context.Inscripcion_Convocatorias.AsNoTracking()
            .Where(item => item.codigo == code)
            .Select(item => new { item.codigo_convocatoria, item.codigo_perfil })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No se encontró la inscripción indicada.");
        }
        var stage = await context.ConvocatoriasEtapa
            .Include(item => item.RubricaCompetencia).ThenInclude(item => item!.Items)
            .SingleOrDefaultAsync(item => item.CodigoConvocatoria == registration.codigo_convocatoria
                && item.CodigoTipoEtapa == StageCodes.AcademicCompetencies,
                cancellationToken);
        if (stage?.RubricaCompetencia is null)
        {
            return StageOperationResult.Failure("La etapa no tiene una rúbrica configurada.");
        }
        var availability = BuildAvailability(stage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(availability.Message!);
        }
        var evaluations = await context.Evaluacion_Competencia
            .Include(item => item.Acta)
            .Include(item => item.Detalle_Evaluacion)
            .Where(item => item.codigo_inscripcion == code)
            .ToArrayAsync(cancellationToken);
        if (evaluations.Length < 2)
        {
            return StageOperationResult.Failure("Se requieren al menos dos evaluaciones completas para consolidar.");
        }
        if (evaluations.Any(item => item.Detalle_Evaluacion.Count != stage.RubricaCompetencia.Items.Count
            || !stage.RubricaCompetencia.Items.Select(rubricItem => (long?)rubricItem.Id).ToHashSet()
                .SetEquals(item.Detalle_Evaluacion.Select(detail => detail.rubrica_item_id))))
        {
            return StageOperationResult.Failure("Hay evaluaciones incompletas; deben corregirse antes de consolidar.");
        }

        var total = Math.Round(evaluations.Average(item => item.total), 4, MidpointRounding.AwayFromZero);
        var eligible = total >= stage.RubricaCompetencia.PuntajeMinimo;
        var now = DateTimeOffset.UtcNow;
        var consolidated = await context.Evaluacion_Competencia_Consolidado
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code, cancellationToken);
        if (consolidated is null)
        {
            consolidated = new Evaluacion_Competencia_Consolidado
            {
                codigo_inscripcion = code,
                codigo_perfil = registration.codigo_perfil
            };
            context.Evaluacion_Competencia_Consolidado.Add(consolidated);
        }
        consolidated.total_ponderado = total;
        consolidated.admitido = eligible;
        consolidated.cantidad_evaluadores = evaluations.Length;
        consolidated.vigente = true;
        consolidated.usuario_consolidacion_id = userId;
        consolidated.fecha_consolidacion = now;

        var result = await context.ResultadosEtapa.SingleOrDefaultAsync(item =>
            item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == code,
            cancellationToken);
        if (result is null)
        {
            result = new ResultadoEtapa
            {
                ConvocatoriaEtapaId = stage.Id,
                CodigoInscripcion = code,
                FechaResultado = now
            };
            context.ResultadosEtapa.Add(result);
        }
        result.Puntaje = total;
        result.Decision = eligible ? StageDecisions.Admitted : StageDecisions.NotAdmitted;
        result.Justificacion = $"Resultado consolidado de {evaluations.Length} evaluador(es).";
        result.UsuarioEvaluadorId = userId;
        result.FechaActualizacion = now;
        await context.SaveChangesAsync(cancellationToken);
        return StageOperationResult.Success(
            $"Resultado consolidado: {total:0.##}/100 - {(eligible ? "APROBADO" : "NO APROBADO")}.");
    }

    public async Task<StageFileDownload?> GenerateConsolidatedPdfAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var workspace = await GetWorkspaceAsync(registrationCode, null, cancellationToken);
        if (workspace?.Consolidation is not { Current: true } consolidation)
        {
            return null;
        }
        var bytes = AcademicCompetencyActPdfGenerator.GenerateConsolidated(
            workspace,
            consolidation,
            workspace.Evaluations,
            ResolveInstitutionalLogoPath());
        return new StageFileDownload(
            new MemoryStream(bytes, writable: false),
            "application/pdf",
            $"acta-consolidada-competencias-{SafeSegment(workspace.RegistrationCode)}.pdf");
    }

    public async Task<StageOperationResult> UploadConsolidatedSignedActAsync(
        string registrationCode,
        StageActUpload act,
        Guid uploaderUserId,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var consolidation = await context.Evaluacion_Competencia_Consolidado
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code, cancellationToken);
        if (consolidation?.vigente != true)
        {
            return StageOperationResult.Failure("Primero debe consolidar el resultado vigente del aspirante.");
        }
        var result = await context.ResultadosEtapa
            .Include(item => item.Acta)
            .Include(item => item.ConvocatoriaEtapa)
            .SingleOrDefaultAsync(item => item.CodigoInscripcion == code
                && item.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.AcademicCompetencies,
                cancellationToken);
        if (result?.Decision is null || result.Puntaje is null)
        {
            return StageOperationResult.Failure("No se encontró el resultado consolidado del aspirante.");
        }
        if (!BuildAvailability(result.ConvocatoriaEtapa).CanWrite)
        {
            return StageOperationResult.Failure("La etapa no está habilitada para cargar actas.");
        }
        var validation = await ReadPdfAsync(act, cancellationToken);
        if (!validation.Succeeded)
        {
            return StageOperationResult.Failure(validation.Error!);
        }

        var storedName = $"{Guid.NewGuid():N}.pdf";
        var relativePath = Path.Combine(
            result.ConvocatoriaEtapa.CodigoConvocatoria.ToString(),
            StageCodes.AcademicCompetencies,
            SafeSegment(code),
            "consolidada",
            storedName);
        var absolutePath = ResolveActPath(relativePath);
        var previousPath = result.Acta is null ? null : ResolveActPath(result.Acta.RutaRelativa);
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, validation.Bytes!, cancellationToken);
        try
        {
            if (result.Acta is null)
            {
                result.Acta = new ResultadoEtapaActa { ResultadoEtapa = result };
            }
            result.Acta.NombreOriginal = Path.GetFileName(act.FileName);
            result.Acta.NombreAlmacenado = storedName;
            result.Acta.RutaRelativa = relativePath;
            result.Acta.TipoContenido = "application/pdf";
            result.Acta.Tamano = validation.Bytes!.LongLength;
            result.Acta.HashSha256 = Convert.ToHexString(SHA256.HashData(validation.Bytes)).ToLowerInvariant();
            result.Acta.UsuarioCargaId = uploaderUserId;
            result.Acta.FechaCarga = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
            if (!string.Equals(previousPath, absolutePath, StringComparison.OrdinalIgnoreCase))
            {
                TryDeleteFile(previousPath);
            }
            return StageOperationResult.Success("El acta consolidada firmada fue cargada correctamente.");
        }
        catch
        {
            TryDeleteFile(absolutePath);
            throw;
        }
    }

    public async Task<StageFileDownload?> GetConsolidatedSignedActAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var act = await context.ResultadosEtapaActa
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.ResultadoEtapa.CodigoInscripcion == NormalizeCode(registrationCode)
                && item.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.AcademicCompetencies,
                cancellationToken);
        if (act is null)
        {
            return null;
        }
        var path = ResolveActPath(act.RutaRelativa);
        return File.Exists(path)
            ? new StageFileDownload(File.OpenRead(path), act.TipoContenido, act.NombreOriginal)
            : null;
    }

    private async Task<AcademicCompetencyConsolidationDto?> LoadConsolidationAsync(
        string code,
        RubricaCompetenciaAcademica rubric,
        CancellationToken cancellationToken)
    {
        var corrected = await CorrectedEvaluation.LoadAsync(context, code, StageCodes.AcademicCompetencies, cancellationToken);
        if (corrected?.Academic?.Consolidation is not null) return corrected.Academic.Consolidation;
        var consolidated = await context.Evaluacion_Competencia_Consolidado.AsNoTracking()
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code, cancellationToken);
        if (consolidated is null)
        {
            return null;
        }
        var evaluationCount = await context.Evaluacion_Competencia.AsNoTracking()
            .CountAsync(item => item.codigo_inscripcion == code, cancellationToken);
        var averages = await context.Detalle_Evaluacion.AsNoTracking()
            .Where(item => item.Evaluacion_Competencia.codigo_inscripcion == code && item.rubrica_item_id != null)
            .GroupBy(item => item.rubrica_item_id!.Value)
            .Select(group => new
            {
                ItemId = group.Key,
                AverageScore = group.Average(item => (decimal)item.calificacionObtenida),
                AverageWeightedScore = group.Average(item => item.calificacionPonderada)
            })
            .ToDictionaryAsync(item => item.ItemId, item => item, cancellationToken);
        var resultAct = await context.ResultadosEtapaActa.AsNoTracking()
            .Where(item => item.ResultadoEtapa.CodigoInscripcion == code
                && item.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.AcademicCompetencies)
            .Select(item => new StageActDto(
                item.NombreOriginal, item.TipoContenido, item.Tamano, item.FechaCarga))
            .SingleOrDefaultAsync(cancellationToken);
        var items = rubric.Items.OrderBy(item => item.Orden).Select(item =>
            new AcademicCompetencyConsolidatedItemDto(
                item.Codigo,
                item.Nombre,
                Math.Round(averages.GetValueOrDefault(item.Id)?.AverageScore ?? 0, 4),
                Math.Round(averages.GetValueOrDefault(item.Id)?.AverageWeightedScore ?? 0, 4)))
            .ToArray();
        return new AcademicCompetencyConsolidationDto(
            consolidated.total_ponderado ?? 0,
            consolidated.admitido ? StageDecisions.Admitted : StageDecisions.NotAdmitted,
            consolidated.cantidad_evaluadores == 0 ? evaluationCount : consolidated.cantidad_evaluadores,
            consolidated.vigente && consolidated.cantidad_evaluadores == evaluationCount,
            items,
            consolidated.fecha_consolidacion,
            resultAct);
    }

    private async Task<RubricaCompetenciaAcademica?> LoadRubricAsync(long id, CancellationToken cancellationToken) =>
        await context.RubricasCompetenciaAcademica.AsNoTracking()
            .Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    private async Task<bool> IsAdmittedAsync(long stageId, string code, CancellationToken cancellationToken) =>
        await context.ResultadosEtapa.AsNoTracking().AnyAsync(item =>
            item.ConvocatoriaEtapaId == stageId && item.CodigoInscripcion == code
            && (item.Rectificacion != null ? item.Rectificacion.DecisionNueva : item.Decision)
                == StageDecisions.Admitted,
            cancellationToken);

    private static AcademicCompetencyRubricDto ToDto(RubricaCompetenciaAcademica rubric) =>
        new(rubric.Id, rubric.Codigo, rubric.Nombre, rubric.Version, rubric.PuntajeMinimo,
            rubric.Items.OrderBy(item => item.Orden).Select(item => new AcademicCompetencyItemDto(
                item.Id, item.Codigo, item.Nombre, item.Descripcion, item.Tipo, item.Orden, item.Peso,
                [
                    new("INFERIOR", "Inferior", item.ValorInferior, item.DescripcionInferior),
                    new("MEDIO", "Medio", item.ValorMedio, item.DescripcionMedio),
                    new("SUPERIOR", "Superior", item.ValorSuperior, item.DescripcionSuperior)
                ])).ToArray());

    private static AcademicEvaluatorSummaryDto ToSummary(
        Evaluacion_Competencia evaluation,
        decimal minimumScore) =>
        new(evaluation.id!.Value, evaluation.identificacion_evaluador, evaluation.nombre_evaluador,
            evaluation.total, Decision(evaluation.total, minimumScore), evaluation.observacion,
            ToAct(evaluation.Acta), evaluation.fecha_actualizacion);

    private static StageActDto? ToAct(EvaluacionCompetenciaActa? act) => act is null
        ? null
        : new StageActDto(act.NombreOriginal, act.TipoContenido, act.Tamano, act.FechaCarga);

    private static string Decision(decimal score, decimal minimum) =>
        score >= minimum ? StageDecisions.Admitted : StageDecisions.NotAdmitted;

    private static string LevelCode(int score, RubricaCompetenciaAcademicaItem item) => score switch
    {
        var value when value == item.ValorInferior => "INFERIOR",
        var value when value == item.ValorMedio => "MEDIO",
        var value when value == item.ValorSuperior => "SUPERIOR",
        _ => string.Empty
    };

    private static CalculationResult Calculate(
        RubricaCompetenciaAcademica rubric,
        IReadOnlyCollection<AcademicCompetencySelectionValue> selections)
    {
        var values = selections.GroupBy(item => item.ItemCode.Trim().ToUpperInvariant())
            .ToDictionary(group => group.Key, group => group.ToArray());
        if (values.Count != rubric.Items.Count || values.Any(item => item.Value.Length != 1))
        {
            return CalculationResult.Failure("Debe calificar una sola vez cada competencia de la rúbrica.");
        }
        var details = new List<CalculatedDetail>();
        foreach (var item in rubric.Items.OrderBy(item => item.Orden))
        {
            if (!values.TryGetValue(item.Codigo.ToUpperInvariant(), out var selected))
            {
                return CalculationResult.Failure($"Falta calificar la competencia {item.Nombre}.");
            }
            var level = selected[0].LevelCode.Trim().ToUpperInvariant();
            var score = level switch
            {
                "INFERIOR" => item.ValorInferior,
                "MEDIO" => item.ValorMedio,
                "SUPERIOR" => item.ValorSuperior,
                _ => 0
            };
            if (score == 0)
            {
                return CalculationResult.Failure($"El nivel indicado para {item.Nombre} no es válido.");
            }
            details.Add(new CalculatedDetail(
                item, score, Math.Round(score * item.Peso / 100m, 4, MidpointRounding.AwayFromZero)));
        }
        if (rubric.Items.Sum(item => item.Peso) != 100)
        {
            return CalculationResult.Failure("Los pesos de la rúbrica no suman 100%.");
        }
        return CalculationResult.Success(details, details.Sum(item => item.WeightedScore));
    }

    private static bool HasChanged(
        Evaluacion_Competencia evaluation,
        string evaluatorName,
        string? observation,
        IReadOnlyCollection<CalculatedDetail> details)
    {
        if (!string.Equals(evaluation.nombre_evaluador, evaluatorName, StringComparison.Ordinal)
            || !string.Equals(evaluation.observacion?.Trim(), observation?.Trim() ?? string.Empty, StringComparison.Ordinal)
            || evaluation.Detalle_Evaluacion.Count != details.Count)
        {
            return true;
        }
        return details.Any(detail => !evaluation.Detalle_Evaluacion.Any(current =>
            current.rubrica_item_id == detail.Item.Id && current.calificacionObtenida == detail.Score));
    }

    private async Task<PdfValidationResult> ReadPdfAsync(StageActUpload act, CancellationToken cancellationToken)
    {
        if (act.Size <= 0 || act.Size > _options.MaxActSizeBytes
            || !Path.GetExtension(act.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return PdfValidationResult.Failure("El acta debe ser un PDF válido y no superar el tamaño permitido.");
        }
        using var output = new MemoryStream();
        await act.Content.CopyToAsync(output, cancellationToken);
        var bytes = output.ToArray();
        if (bytes.Length < 5 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
        {
            return PdfValidationResult.Failure("El archivo seleccionado no tiene una firma PDF válida.");
        }
        return PdfValidationResult.Success(bytes);
    }

    private string ResolveInstitutionalLogoPath()
    {
        var path = Path.IsPathRooted(_options.InstitutionalLogoPath)
            ? _options.InstitutionalLogoPath
            : Path.Combine(AppContext.BaseDirectory, _options.InstitutionalLogoPath);
        path = Path.GetFullPath(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("No se encontró el logo institucional configurado.", path);
        }
        return path;
    }

    private string ResolveActPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(_options.ResultActsDirectory))
        {
            throw new InvalidOperationException("No se configuró StageDocuments:ResultActsDirectory.");
        }
        var configuredRoot = Path.IsPathRooted(_options.ResultActsDirectory)
            ? _options.ResultActsDirectory
            : Path.Combine(AppContext.BaseDirectory, _options.ResultActsDirectory);
        var root = Path.GetFullPath(configuredRoot);
        var path = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta del acta no es válida.");
        }
        return path;
    }

    private static StageAvailabilityDto BuildAvailability(ConvocatoriaEtapa stage)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var enabled = stage.Activa && today >= stage.FechaInicio && today <= stage.FechaFin;
        var message = enabled ? null : !stage.Activa
            ? "La etapa de competencias académicas está deshabilitada."
            : today < stage.FechaInicio
                ? $"La etapa inicia el {stage.FechaInicio:dd/MM/yyyy}."
                : $"La etapa finalizó el {stage.FechaFin:dd/MM/yyyy}.";
        return new StageAvailabilityDto(enabled, stage.FechaInicio, stage.FechaFin, message);
    }

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();
    private static string NormalizeEvaluatorId(string value) => value.Trim().ToUpperInvariant();
    private static string SafeSegment(string value) => string.Concat(value.Select(character =>
        char.IsLetterOrDigit(character) || character is '-' or '_' ? character : '_'));
    private static void TryDeleteFile(string? path)
    {
        try { if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) File.Delete(path); }
        catch { /* La limpieza no debe revertir una transacción ya confirmada. */ }
    }

    private sealed record CalculatedDetail(
        RubricaCompetenciaAcademicaItem Item, int Score, decimal WeightedScore);
    private sealed record CalculationResult(
        bool Succeeded, string? Error, IReadOnlyCollection<CalculatedDetail>? Details, decimal Total)
    {
        public static CalculationResult Failure(string error) => new(false, error, null, 0);
        public static CalculationResult Success(IReadOnlyCollection<CalculatedDetail> details, decimal total) =>
            new(true, null, details, total);
    }
    private sealed record PdfValidationResult(bool Succeeded, string? Error, byte[]? Bytes)
    {
        public static PdfValidationResult Failure(string error) => new(false, error, null);
        public static PdfValidationResult Success(byte[] bytes) => new(true, null, bytes);
    }
}
