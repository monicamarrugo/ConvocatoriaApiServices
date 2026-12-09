using System.Security.Cryptography;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class ResumeEvaluationService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options) : IResumeEvaluationService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<ResumeEvaluationDashboardDto?> GetDashboardAsync(
        int callCode,
        string? profileCode,
        int? commissionId,
        CancellationToken cancellationToken)
    {
        var call = await context.Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == callCode)
            .Select(item => new { item.codigo, item.nombre })
            .SingleOrDefaultAsync(cancellationToken);
        if (call is null)
        {
            return null;
        }

        var stages = await context.ConvocatoriasEtapa
            .AsNoTracking()
            .Where(item =>
                item.CodigoConvocatoria == callCode
                && (item.CodigoTipoEtapa == StageCodes.PsychologicalTest
                    || item.CodigoTipoEtapa == StageCodes.ResumeEvaluation))
            .ToListAsync(cancellationToken);
        var psychologicalStageId = stages
            .Where(item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest)
            .Select(item => item.Id)
            .SingleOrDefault();
        var resumeStage = stages.SingleOrDefault(
            item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation);
        if (psychologicalStageId == 0 || resumeStage?.RubricaHojaVidaId is null)
        {
            return null;
        }

        var admittedCodes = await context.ResultadosEtapa
            .AsNoTracking()
            .Where(item =>
                item.ConvocatoriaEtapaId == psychologicalStageId
                && (item.Rectificacion != null
                    ? item.Rectificacion.DecisionNueva
                    : item.Decision) == StageDecisions.Admitted)
            .Select(item => item.CodigoInscripcion)
            .ToArrayAsync(cancellationToken);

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

        var applicants = await query.ToListAsync(cancellationToken);
        var applicantCodes = applicants.Select(item => item.RegistrationCode).ToArray();
        var savedEvaluations = applicantCodes.Length == 0
            ? []
            : await context.EvaluacionesHojaVida
                .AsNoTracking()
                .Where(item => applicantCodes.Contains(item.CodigoInscripcion))
                .Select(item => new
                {
                    item.CodigoInscripcion,
                    item.PuntajeTotal,
                    item.Elegible
                })
                .ToArrayAsync(cancellationToken);
        var evaluations = savedEvaluations.ToDictionary(
            item => item.CodigoInscripcion,
            item => (Score: item.PuntajeTotal, Eligible: item.Elegible));

        var correctedResults = await context.RectificacionesResultadoEtapa.AsNoTracking()
            .Where(x => x.ResultadoEtapa.ConvocatoriaEtapaId == resumeStage.Id)
            .Select(x => new { x.ResultadoEtapa.CodigoInscripcion, x.PuntajeNuevo, x.DecisionNueva }).ToArrayAsync(cancellationToken);
        foreach (var corrected in correctedResults)
            if (corrected.PuntajeNuevo.HasValue)
                evaluations[corrected.CodigoInscripcion] = (corrected.PuntajeNuevo.Value, corrected.DecisionNueva == StageDecisions.Admitted);

        var profiles = applicants
            .GroupBy(item => item.ProfileCode)
            .Select(group => new ResumeProfileDto(group.Key, group.First().ProfileName))
            .OrderBy(item => item.Code)
            .ToArray();
        var normalizedProfile = string.IsNullOrWhiteSpace(profileCode)
            ? null
            : profileCode.Trim();
        var filtered = normalizedProfile is null
            ? applicants
            : applicants.Where(item => item.ProfileCode == normalizedProfile);
        var applicantDtos = filtered.Select(item =>
        {
            var evaluated = evaluations.TryGetValue(item.RegistrationCode, out var evaluation);
            return new ResumeApplicantDto(
                item.RegistrationCode,
                item.Identification,
                item.FirstNames,
                item.LastNames,
                item.ProfileCode,
                item.ProfileName,
                evaluated,
                evaluated ? evaluation.Score : null,
                evaluated
                    ? evaluation.Eligible ? StageDecisions.Admitted : StageDecisions.NotAdmitted
                    : null);
        }).ToArray();

        return new ResumeEvaluationDashboardDto(
            call.codigo,
            call.nombre,
            normalizedProfile,
            BuildAvailability(resumeStage),
            profiles,
            applicantDtos);
    }

    public Task<ResumeEvaluationDto?> GetEvaluationAsync(string registrationCode, CancellationToken cancellationToken)
        => GetEvaluationAsync(registrationCode, cancellationToken, publishedOnly: false);

    private async Task<ResumeEvaluationDto?> GetEvaluationAsync(
        string registrationCode, CancellationToken cancellationToken, bool publishedOnly)
    {
        var normalizedCode = NormalizeCode(registrationCode);
        var corrected = await CorrectedEvaluation.LoadAsync(context, normalizedCode, StageCodes.ResumeEvaluation, cancellationToken, publishedOnly);
        if (corrected?.Resume is not null) return corrected.Resume;
        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == normalizedCode)
            .Select(item => new
            {
                item.codigo,
                item.codigo_convocatoria,
                item.codigo_perfil,
                item.identificacion_participante
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return null;
        }

        var stages = await context.ConvocatoriasEtapa
            .AsNoTracking()
            .Where(item =>
                item.CodigoConvocatoria == registration.codigo_convocatoria
                && (item.CodigoTipoEtapa == StageCodes.PsychologicalTest
                    || item.CodigoTipoEtapa == StageCodes.ResumeEvaluation))
            .ToListAsync(cancellationToken);
        var psychologicalStageId = stages
            .Where(item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest)
            .Select(item => item.Id)
            .SingleOrDefault();
        var resumeStage = stages.SingleOrDefault(
            item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation);
        if (psychologicalStageId == 0
            || resumeStage?.RubricaHojaVidaId is null
            || !await IsPsychologicallyAdmittedAsync(
                psychologicalStageId,
                normalizedCode,
                cancellationToken))
        {
            return null;
        }

        var rubric = await LoadRubricAsync(resumeStage.RubricaHojaVidaId.Value, cancellationToken);
        if (rubric is null)
        {
            return null;
        }

        var participant = await context.Participantes
            .AsNoTracking()
            .Where(item => item.identificacion == registration.identificacion_participante)
            .Select(item => new { item.identificacion, item.nombres, item.apellidos })
            .SingleAsync(cancellationToken);
        var callName = await context.Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == registration.codigo_convocatoria)
            .Select(item => item.nombre)
            .SingleAsync(cancellationToken);
        var location = await context.FacultadPerfil
            .AsNoTracking()
            .Where(item => item.perfil == registration.codigo_perfil)
            .OrderBy(item => item.id)
            .Select(item => new { item.facultad, item.programa })
            .FirstOrDefaultAsync(cancellationToken);
        var evaluation = await context.EvaluacionesHojaVida
            .AsNoTracking()
            .Include(item => item.Detalles)
                .ThenInclude(item => item.Campos)
            .SingleOrDefaultAsync(
                item => item.CodigoInscripcion == normalizedCode,
                cancellationToken);
        var act = await context.ResultadosEtapaActa
            .AsNoTracking()
            .Where(item =>
                item.ResultadoEtapa.ConvocatoriaEtapaId == resumeStage.Id
                && item.ResultadoEtapa.CodigoInscripcion == normalizedCode)
            .Select(item => new StageActDto(
                item.NombreOriginal,
                item.TipoContenido,
                item.Tamano,
                item.FechaCarga))
            .SingleOrDefaultAsync(cancellationToken);

        var calculated = Calculate(rubric, evaluation?.Detalles.ToArray() ?? []);
        return new ResumeEvaluationDto(
            registration.codigo_convocatoria,
            callName,
            normalizedCode,
            participant.identificacion,
            $"{participant.nombres} {participant.apellidos}".Trim(),
            location?.facultad ?? string.Empty,
            location?.programa ?? string.Empty,
            registration.codigo_perfil,
            evaluation is not null,
            ToDto(rubric),
            calculated.Selections,
            calculated.CategoryTotals,
            calculated.AspectTotals,
            calculated.Total,
            evaluation is null
                ? null
                : calculated.Total >= rubric.PuntajeMinimo
                    ? StageDecisions.Admitted
                    : StageDecisions.NotAdmitted,
            evaluation?.ObservacionGeneral ?? string.Empty,
            act,
            BuildAvailability(resumeStage));
    }

    public async Task<ResumeEvaluationDto?> CalculateCorrectionAsync(
        ResumeEvaluationDto original, IReadOnlyCollection<ResumeSelectionValue> selections,
        string observation, CancellationToken cancellationToken)
    {
        var rubric = await context.RubricasHojaVida.AsNoTracking()
            .Where(x => x.Codigo == original.Rubric.Code && x.Version == original.Rubric.Version)
            .Select(x => (long?)x.Id).SingleOrDefaultAsync(cancellationToken);
        if (rubric is null) return null;
        var entity = await LoadRubricAsync(rubric.Value, cancellationToken);
        if (entity is null) return null;
        var validation = ValidateSelections(entity, selections);
        if (!validation.Succeeded) return null;
        var calculated = Calculate(entity, validation.Details!);
        return original with { Selections = calculated.Selections, CategoryTotals = calculated.CategoryTotals,
            AspectTotals = calculated.AspectTotals, TotalScore = calculated.Total,
            Decision = calculated.Total >= original.Rubric.MinimumScore ? StageDecisions.Admitted : StageDecisions.NotAdmitted,
            GeneralObservation = observation, Act = null };
    }

    public async Task<StageOperationResult> SaveEvaluationAsync(
        SaveResumeEvaluationCommand command,
        CancellationToken cancellationToken)
    {
        if (await context.RectificacionesResultadoEtapa.AnyAsync(x =>
            x.ResultadoEtapa.CodigoInscripcion == command.RegistrationCode.Trim().ToUpper()
            && x.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.ResumeEvaluation, cancellationToken))
            return StageOperationResult.Failure("La evaluación ya tiene una rectificación vigente por reclamación.");

        var normalizedCode = NormalizeCode(command.RegistrationCode);
        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item =>
                item.codigo == normalizedCode
                && item.codigo_convocatoria == command.CallCode)
            .Select(item => new { item.codigo, item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure(
                "La inscripción no pertenece a la convocatoria seleccionada.");
        }

        var stages = await context.ConvocatoriasEtapa
            .Where(item =>
                item.CodigoConvocatoria == command.CallCode
                && (item.CodigoTipoEtapa == StageCodes.PsychologicalTest
                    || item.CodigoTipoEtapa == StageCodes.ResumeEvaluation))
            .ToListAsync(cancellationToken);
        var psychologicalStageId = stages
            .Where(item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest)
            .Select(item => item.Id)
            .SingleOrDefault();
        var resumeStage = stages.SingleOrDefault(
            item => item.CodigoTipoEtapa == StageCodes.ResumeEvaluation);
        if (psychologicalStageId == 0 || resumeStage?.RubricaHojaVidaId is null)
        {
            return StageOperationResult.Failure(
                "Las etapas de Psicología y Hoja de Vida deben estar configuradas.");
        }

        var availability = BuildAvailability(resumeStage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(
                availability.Message ?? "La etapa no está habilitada para guardar evaluaciones.");
        }

        if (!await IsPsychologicallyAdmittedAsync(
                psychologicalStageId,
                normalizedCode,
                cancellationToken))
        {
            return StageOperationResult.Failure(
                "El aspirante no fue admitido en la prueba psicológica.");
        }

        var rubric = await LoadRubricAsync(resumeStage.RubricaHojaVidaId.Value, cancellationToken);
        if (rubric is null)
        {
            return StageOperationResult.Failure(
                "No se encontró la rúbrica configurada para la etapa.");
        }

        var validation = ValidateSelections(rubric, command.Selections ?? []);
        if (!validation.Succeeded)
        {
            return StageOperationResult.Failure(validation.Error!);
        }

        var calculated = Calculate(rubric, validation.Details!);
        var now = DateTimeOffset.UtcNow;
        var evaluation = await context.EvaluacionesHojaVida
            .Include(item => item.Detalles)
                .ThenInclude(item => item.Campos)
            .SingleOrDefaultAsync(
                item => item.CodigoInscripcion == normalizedCode,
                cancellationToken);
        var normalizedObservation = command.GeneralObservation?.Trim() ?? string.Empty;
        var evaluationChanged = HasEvaluationChanged(
            evaluation,
            rubric.Id,
            calculated.Total,
            calculated.Total >= rubric.PuntajeMinimo,
            normalizedObservation,
            validation.Details!);
        if (evaluation is null)
        {
            evaluation = new EvaluacionHojaVida
            {
                CodigoInscripcion = normalizedCode,
                FechaCreacion = now
            };
            context.EvaluacionesHojaVida.Add(evaluation);
        }
        else
        {
            context.EvaluacionesHojaVidaDetalles.RemoveRange(evaluation.Detalles);
        }

        evaluation.RubricaId = rubric.Id;
        evaluation.PuntajeTotal = calculated.Total;
        evaluation.Elegible = calculated.Total >= rubric.PuntajeMinimo;
        evaluation.ObservacionGeneral = normalizedObservation;
        evaluation.UsuarioEvaluadorId = command.EvaluatorUserId;
        evaluation.FechaActualizacion = now;
        evaluation.Detalles = validation.Details!
            .Select(item => new EvaluacionHojaVidaDetalle
            {
                CategoriaId = item.CategoriaId,
                CriterioId = item.CriterioId,
                NumeroProducto = item.NumeroProducto,
                NombreProducto = item.NombreProducto,
                PuntajeAsignado = item.PuntajeAsignado,
                Campos = item.Campos.Select(field => new EvaluacionHojaVidaDetalleCampo
                {
                    CampoId = field.CampoId,
                    Valor = field.Valor,
                    TextoMostrado = field.TextoMostrado
                }).ToList()
            })
            .ToList();

        var result = await context.ResultadosEtapa
            .Include(item => item.Acta)
            .SingleOrDefaultAsync(
            item =>
                item.ConvocatoriaEtapaId == resumeStage.Id
                && item.CodigoInscripcion == normalizedCode,
            cancellationToken);
        if (result is null)
        {
            result = new ResultadoEtapa
            {
                ConvocatoriaEtapaId = resumeStage.Id,
                CodigoInscripcion = normalizedCode,
                FechaResultado = now
            };
            context.ResultadosEtapa.Add(result);
        }

        result.Puntaje = calculated.Total;
        result.Decision = evaluation.Elegible
            ? StageDecisions.Admitted
            : StageDecisions.NotAdmitted;
        result.Justificacion = evaluation.ObservacionGeneral;
        result.UsuarioEvaluadorId = command.EvaluatorUserId;
        result.FechaActualizacion = now;

        string? invalidatedActPath = null;
        if (evaluationChanged && result.Acta is not null)
        {
            invalidatedActPath = ResolveActPath(result.Acta.RutaRelativa);
            context.ResultadosEtapaActa.Remove(result.Acta);
            result.Acta = null;
        }

        await context.SaveChangesAsync(cancellationToken);
        TryDeleteFile(invalidatedActPath);
        var message =
            $"Evaluación guardada. Puntaje total: {calculated.Total:0.##}/100. "
            + $"Resultado: {(evaluation.Elegible ? "APROBADO" : "NO APROBADO")}.";
        if (invalidatedActPath is not null)
        {
            message += " El acta firmada anterior fue invalidada; debe generar y cargar una nueva.";
        }

        return StageOperationResult.Success(message);
    }

    public async Task<StageFileDownload?> GenerateEvaluationPdfAsync(
        string registrationCode,
        CancellationToken cancellationToken,
        bool includeSignatures = true, bool publishedOnly = false)
    {
        var evaluation = await GetEvaluationAsync(registrationCode, cancellationToken, publishedOnly);
        if (evaluation is null || !evaluation.Evaluated)
        {
            return null;
        }

        var bytes = ResumeEvaluationPdfGenerator.Generate(
            evaluation,
            ResolveInstitutionalLogoPath(),
            includeSignatures);
        return new StageFileDownload(
            new MemoryStream(bytes, writable: false),
            "application/pdf",
            $"estudio-hoja-vida-{SafeFileSegment(evaluation.RegistrationCode)}.pdf");
    }

    public async Task<StageOperationResult> UploadSignedActAsync(
        UploadResumeEvaluationActCommand command,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeCode(command.RegistrationCode);
        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == normalizedCode)
            .Select(item => new { item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No se encontró la inscripción indicada.");
        }

        var stage = await context.ConvocatoriasEtapa
            .SingleOrDefaultAsync(item =>
                item.CodigoConvocatoria == registration.codigo_convocatoria
                && item.CodigoTipoEtapa == StageCodes.ResumeEvaluation,
                cancellationToken);
        if (stage is null)
        {
            return StageOperationResult.Failure(
                "La etapa de estudio de hoja de vida no está configurada para esta convocatoria.");
        }

        var availability = BuildAvailability(stage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(
                availability.Message ?? "La etapa no está habilitada para cargar el acta.");
        }

        var result = await context.ResultadosEtapa
            .Include(item => item.Acta)
            .SingleOrDefaultAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id
                && item.CodigoInscripcion == normalizedCode,
                cancellationToken);
        if (result?.Decision is null)
        {
            return StageOperationResult.Failure(
                "Primero debe guardar la evaluación de hoja de vida.");
        }

        var actValidation = await ReadAndValidateActAsync(command.Act, cancellationToken);
        if (!actValidation.Succeeded)
        {
            return StageOperationResult.Failure(actValidation.Error!);
        }

        var storedName = $"{Guid.NewGuid():N}.pdf";
        var relativePath = Path.Combine(
            registration.codigo_convocatoria.ToString(),
            StageCodes.ResumeEvaluation,
            SafeFileSegment(normalizedCode),
            storedName);
        var absolutePath = ResolveActPath(relativePath);
        var oldAbsolutePath = result.Acta is null
            ? null
            : ResolveActPath(result.Acta.RutaRelativa);
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, actValidation.Bytes!, cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var now = DateTimeOffset.UtcNow;
            if (result.Acta is null)
            {
                result.Acta = new ResultadoEtapaActa { ResultadoEtapa = result };
            }

            result.Acta.NombreOriginal = Path.GetFileName(command.Act.FileName);
            result.Acta.NombreAlmacenado = storedName;
            result.Acta.RutaRelativa = relativePath;
            result.Acta.TipoContenido = "application/pdf";
            result.Acta.Tamano = actValidation.Bytes!.LongLength;
            result.Acta.HashSha256 = Convert.ToHexString(
                SHA256.HashData(actValidation.Bytes)).ToLowerInvariant();
            result.Acta.UsuarioCargaId = command.UploaderUserId;
            result.Acta.FechaCarga = now;

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            if (!string.Equals(oldAbsolutePath, absolutePath, StringComparison.OrdinalIgnoreCase))
            {
                TryDeleteFile(oldAbsolutePath);
            }

            return StageOperationResult.Success(
                "El acta firmada de la evaluación fue cargada correctamente.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            TryDeleteFile(absolutePath);
            throw;
        }
    }

    public async Task<StageFileDownload?> GetSignedActAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeCode(registrationCode);
        var act = await context.ResultadosEtapaActa
            .AsNoTracking()
            .Where(item =>
                item.ResultadoEtapa.CodigoInscripcion == normalizedCode
                && item.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa
                    == StageCodes.ResumeEvaluation)
            .Select(item => new
            {
                item.RutaRelativa,
                item.NombreOriginal,
                item.TipoContenido
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (act is null)
        {
            return null;
        }

        var fullPath = ResolveActPath(act.RutaRelativa);
        return File.Exists(fullPath)
            ? new StageFileDownload(
                File.OpenRead(fullPath),
                act.TipoContenido,
                act.NombreOriginal)
            : null;
    }

    private async Task<RubricaHojaVida?> LoadRubricAsync(
        long rubricId,
        CancellationToken cancellationToken) =>
        await context.RubricasHojaVida
            .AsNoTracking()
            .Include(item => item.Aspectos)
                .ThenInclude(item => item.Categorias)
                    .ThenInclude(item => item.Criterios)
                        .ThenInclude(item => item.Campos)
                            .ThenInclude(item => item.Opciones)
            .SingleOrDefaultAsync(item => item.Id == rubricId, cancellationToken);

    private async Task<bool> IsPsychologicallyAdmittedAsync(
        long stageId,
        string registrationCode,
        CancellationToken cancellationToken) =>
        await context.ResultadosEtapa
            .AsNoTracking()
            .AnyAsync(item =>
                item.ConvocatoriaEtapaId == stageId
                && item.CodigoInscripcion == registrationCode
                && (item.Rectificacion != null
                    ? item.Rectificacion.DecisionNueva
                    : item.Decision) == StageDecisions.Admitted,
                cancellationToken);

    private static SelectionValidation ValidateSelections(
        RubricaHojaVida rubric,
        IReadOnlyCollection<ResumeSelectionValue> submitted)
    {
        var categories = rubric.Aspectos
            .SelectMany(item => item.Categorias)
            .ToDictionary(item => item.Codigo, StringComparer.OrdinalIgnoreCase);
        var normalized = submitted
            .Where(item =>
                !string.IsNullOrWhiteSpace(item.CategoryCode)
                && !string.IsNullOrWhiteSpace(item.CriterionCode))
            .ToArray();
        if (normalized.Length != submitted.Count)
        {
            return SelectionValidation.Failure(
                "Las selecciones contienen categorías o criterios incompletos.");
        }

        var details = new List<EvaluacionHojaVidaDetalle>();
        foreach (var categoryGroup in normalized.GroupBy(
                     item => item.CategoryCode.Trim(),
                     StringComparer.OrdinalIgnoreCase))
        {
            if (!categories.TryGetValue(categoryGroup.Key, out var category))
            {
                return SelectionValidation.Failure(
                    $"La categoría {categoryGroup.Key} no pertenece a la rúbrica.");
            }

            var criteria = category.Criterios.ToDictionary(
                item => item.Codigo,
                StringComparer.OrdinalIgnoreCase);
            var values = categoryGroup.ToArray();
            if (category.Codigo == "DOCENCIA_NIVEL_INGLES")
            {
                var englishLevels = values.Count(item =>
                    item.CriterionCode.Trim().StartsWith("INGLES_", StringComparison.OrdinalIgnoreCase));
                var teachingDegrees = values.Count(item =>
                    item.CriterionCode.Trim() is "DIPLOMADO_DOCENCIA"
                        or "ESPECIALIZACION_DOCENCIA"
                        or "MAESTRIA_DOCENCIA");
                if (englishLevels > 1 || teachingDegrees > 1)
                {
                    return SelectionValidation.Failure(
                        "Solo puede seleccionar un nivel de inglés y una formación en docencia universitaria.");
                }
            }

            if (category.ModoSeleccion == ResumeSelectionModes.SingleChoice
                && values.Length > 1)
            {
                return SelectionValidation.Failure(
                    $"La categoría \"{category.Nombre}\" solo permite seleccionar un rango.");
            }

            if (category.ModoSeleccion == ResumeSelectionModes.Independent
                && values.GroupBy(item => item.CriterionCode.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Any(group => group.Count() > 1))
            {
                return SelectionValidation.Failure(
                    $"La categoría \"{category.Nombre}\" contiene criterios repetidos.");
            }

            if (category.ModoSeleccion == ResumeSelectionModes.Repeatable
                && values.GroupBy(item => item.ProductNumber).Any(group => group.Count() > 1))
            {
                return SelectionValidation.Failure(
                    $"La categoría \"{category.Nombre}\" contiene productos repetidos.");
            }

            foreach (var value in values)
            {
                if (!criteria.TryGetValue(value.CriterionCode.Trim(), out var criterion))
                {
                    return SelectionValidation.Failure(
                        $"El criterio {value.CriterionCode} no pertenece a la categoría \"{category.Nombre}\".");
                }

                var productNumber = category.ModoSeleccion switch
                {
                    ResumeSelectionModes.Independent => criterion.Orden,
                    ResumeSelectionModes.SingleChoice => 1,
                    _ => value.ProductNumber
                };
                if (productNumber < 1 || productNumber > category.CantidadMaximaProductos)
                {
                    return SelectionValidation.Failure(
                        $"El número de producto de \"{category.Nombre}\" está fuera del rango permitido.");
                }

                var productName = value.ProductName?.Trim();
                var configuredFields = criterion.Campos
                    .Where(item => item.Activo)
                    .OrderBy(item => item.Orden)
                    .ToArray();
                var replacesProductName = configuredFields.Any(item => item.ReemplazaNombreProducto);
                if (replacesProductName)
                {
                    productName = null;
                }

                if (category.RequiereNombreProducto
                    && !replacesProductName
                    && string.IsNullOrWhiteSpace(productName))
                {
                    return SelectionValidation.Failure(
                        $"Debe indicar el nombre del producto para \"{criterion.Nombre}\".");
                }

                if (productName?.Length > 500)
                {
                    return SelectionValidation.Failure(
                        "El nombre de un producto no puede superar 500 caracteres.");
                }

                var submittedFields = value.FieldValues ?? [];
                if (submittedFields.Any(item => string.IsNullOrWhiteSpace(item.FieldCode))
                    || submittedFields
                        .GroupBy(item => item.FieldCode.Trim(), StringComparer.OrdinalIgnoreCase)
                        .Any(group => group.Count() > 1))
                {
                    return SelectionValidation.Failure(
                        $"Los campos adicionales de \"{criterion.Nombre}\" no tienen un formato válido.");
                }

                var configuredByCode = configuredFields.ToDictionary(
                    item => item.Codigo,
                    StringComparer.OrdinalIgnoreCase);
                var submittedByCode = submittedFields.ToDictionary(
                    item => item.FieldCode.Trim(),
                    StringComparer.OrdinalIgnoreCase);
                var unknownField = submittedByCode.Keys.FirstOrDefault(
                    code => !configuredByCode.ContainsKey(code));
                if (unknownField is not null)
                {
                    return SelectionValidation.Failure(
                        $"El campo {unknownField} no está configurado para \"{criterion.Nombre}\".");
                }

                var fieldValues = new List<EvaluacionHojaVidaDetalleCampo>();
                foreach (var field in configuredFields)
                {
                    submittedByCode.TryGetValue(field.Codigo, out var submittedField);
                    var fieldValue = submittedField?.Value?.Trim();
                    if (field.Requerido && string.IsNullOrWhiteSpace(fieldValue))
                    {
                        return SelectionValidation.Failure(
                            $"Debe completar \"{field.Etiqueta}\" para \"{criterion.Nombre}\".");
                    }

                    if (string.IsNullOrWhiteSpace(fieldValue))
                    {
                        continue;
                    }
                    if (fieldValue.Length > 500)
                    {
                        return SelectionValidation.Failure(
                            $"El valor de \"{field.Etiqueta}\" no puede superar 500 caracteres.");
                    }

                    string displayText;
                    if (field.Tipo == ResumeCriterionFieldTypes.List)
                    {
                        var option = field.Opciones.FirstOrDefault(item =>
                            item.Activa
                            && string.Equals(item.Codigo, fieldValue, StringComparison.OrdinalIgnoreCase));
                        if (option is null)
                        {
                            return SelectionValidation.Failure(
                                $"La opción seleccionada para \"{field.Etiqueta}\" no es válida.");
                        }

                        fieldValue = option.Codigo;
                        displayText = option.Nombre;
                    }
                    else if (field.Tipo == ResumeCriterionFieldTypes.Text)
                    {
                        displayText = fieldValue;
                    }
                    else
                    {
                        return SelectionValidation.Failure(
                            $"El tipo del campo \"{field.Etiqueta}\" no está soportado.");
                    }

                    fieldValues.Add(new EvaluacionHojaVidaDetalleCampo
                    {
                        CampoId = field.Id,
                        Valor = fieldValue,
                        TextoMostrado = displayText
                    });
                }

                details.Add(new EvaluacionHojaVidaDetalle
                {
                    CategoriaId = category.Id,
                    CriterioId = criterion.Id,
                    NumeroProducto = productNumber,
                    NombreProducto = productName,
                    PuntajeAsignado = criterion.PuntajePorProducto,
                    Campos = fieldValues
                });
            }
        }

        return SelectionValidation.Success(details);
    }

    private static CalculatedEvaluation Calculate(
        RubricaHojaVida rubric,
        IReadOnlyCollection<EvaluacionHojaVidaDetalle> details)
    {
        var detailByCategory = details
            .GroupBy(item => item.CategoriaId)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var categoryTotals = new List<ResumeCategoryTotalDto>();
        var aspectTotals = new List<ResumeAspectTotalDto>();
        var selections = new List<ResumeSelectionDto>();
        decimal total = 0;

        foreach (var aspect in rubric.Aspectos.OrderBy(item => item.Orden))
        {
            decimal aspectSubtotal = 0;
            foreach (var category in aspect.Categorias.OrderBy(item => item.Orden))
            {
                var categoryDetails = detailByCategory.GetValueOrDefault(category.Id) ?? [];
                var categoryTotal = Math.Min(
                    categoryDetails.Sum(item => item.PuntajeAsignado),
                    category.PuntajeMaximoCategoria);
                categoryTotals.Add(new ResumeCategoryTotalDto(category.Codigo, categoryTotal));
                aspectSubtotal += categoryTotal;

                var criteria = category.Criterios.ToDictionary(item => item.Id);
                selections.AddRange(categoryDetails.Select(item =>
                {
                    var criterion = criteria[item.CriterioId];
                    var fields = criterion.Campos.ToDictionary(field => field.Id);
                    return new ResumeSelectionDto(
                        category.Codigo,
                        criterion.Codigo,
                        item.NumeroProducto,
                        item.NombreProducto,
                        item.PuntajeAsignado,
                        item.Campos
                            .Where(field => fields.ContainsKey(field.CampoId))
                            .OrderBy(field => fields[field.CampoId].Orden)
                            .Select(field => new ResumeSelectionFieldValueDto(
                                fields[field.CampoId].Codigo,
                                field.Valor,
                                field.TextoMostrado))
                            .ToArray());
                }));
            }

            var aspectTotal = Math.Min(aspectSubtotal, aspect.PuntajeMaximo);
            aspectTotals.Add(new ResumeAspectTotalDto(aspect.Codigo, aspectTotal));
            total += aspectTotal;
        }

        return new CalculatedEvaluation(
            selections,
            categoryTotals,
            aspectTotals,
            total);
    }

    private static ResumeRubricDto ToDto(RubricaHojaVida rubric) =>
        new(
            rubric.Codigo,
            rubric.Nombre,
            rubric.Version,
            rubric.PuntajeMinimo,
            rubric.Aspectos
                .OrderBy(item => item.Orden)
                .Select(aspect => new ResumeAspectDto(
                    aspect.Codigo,
                    aspect.Nombre,
                    aspect.Orden,
                    aspect.PuntajeMaximo,
                    aspect.Categorias
                        .OrderBy(item => item.Orden)
                        .Select(category => new ResumeCategoryDto(
                            category.Codigo,
                            category.Nombre,
                            category.Orden,
                            category.PuntajeMaximoCategoria,
                            category.ModoSeleccion,
                            category.CantidadMaximaProductos,
                            category.RequiereNombreProducto,
                            category.Criterios
                                .OrderBy(item => item.Orden)
                                .Select(criterion => new ResumeCriterionDto(
                                    criterion.Codigo,
                                    criterion.Nombre,
                                    criterion.Orden,
                                    criterion.PuntajePorProducto,
                                    criterion.Campos
                                        .Where(field => field.Activo)
                                        .OrderBy(field => field.Orden)
                                        .Select(field => new ResumeCriterionFieldDto(
                                            field.Codigo,
                                            field.Etiqueta,
                                            field.Tipo,
                                            field.Requerido,
                                            field.Orden,
                                            field.TextoAyuda,
                                            field.ReemplazaNombreProducto,
                                            field.Opciones
                                                .Where(option => option.Activa)
                                                .OrderBy(option => option.Orden)
                                                .Select(option => new ResumeCriterionFieldOptionDto(
                                                    option.Codigo,
                                                    option.Nombre,
                                                    option.Orden))
                                                .ToArray()))
                                        .ToArray()))
                                .ToArray()))
                        .ToArray()))
                .ToArray());

    private static StageAvailabilityDto BuildAvailability(ConvocatoriaEtapa stage)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var canWrite = stage.Activa && stage.FechaInicio <= today && today <= stage.FechaFin;
        var message = canWrite
            ? null
            : !stage.Activa
                ? "La etapa de estudio de hoja de vida está deshabilitada."
                : today < stage.FechaInicio
                    ? $"La etapa estará habilitada desde el {stage.FechaInicio:dd/MM/yyyy}."
                    : $"La etapa finalizó el {stage.FechaFin:dd/MM/yyyy}.";
        return new StageAvailabilityDto(canWrite, stage.FechaInicio, stage.FechaFin, message);
    }

    private static bool HasEvaluationChanged(
        EvaluacionHojaVida? current,
        long rubricId,
        decimal total,
        bool eligible,
        string observation,
        IReadOnlyCollection<EvaluacionHojaVidaDetalle> proposedDetails)
    {
        if (current is null
            || current.RubricaId != rubricId
            || current.PuntajeTotal != total
            || current.Elegible != eligible
            || !string.Equals(
                current.ObservacionGeneral,
                observation,
                StringComparison.Ordinal))
        {
            return true;
        }

        var saved = current.Detalles
            .OrderBy(item => item.CategoriaId)
            .ThenBy(item => item.NumeroProducto)
            .ThenBy(item => item.CriterioId)
            .ToArray();
        var proposed = proposedDetails
            .OrderBy(item => item.CategoriaId)
            .ThenBy(item => item.NumeroProducto)
            .ThenBy(item => item.CriterioId)
            .ToArray();
        if (saved.Length != proposed.Length)
        {
            return true;
        }

        for (var index = 0; index < saved.Length; index++)
        {
            var savedDetail = saved[index];
            var proposedDetail = proposed[index];
            if (savedDetail.CategoriaId != proposedDetail.CategoriaId
                || savedDetail.CriterioId != proposedDetail.CriterioId
                || savedDetail.NumeroProducto != proposedDetail.NumeroProducto
                || savedDetail.PuntajeAsignado != proposedDetail.PuntajeAsignado
                || !string.Equals(
                    savedDetail.NombreProducto,
                    proposedDetail.NombreProducto,
                    StringComparison.Ordinal))
            {
                return true;
            }

            var savedFields = savedDetail.Campos
                .OrderBy(item => item.CampoId)
                .ToArray();
            var proposedFields = proposedDetail.Campos
                .OrderBy(item => item.CampoId)
                .ToArray();
            if (savedFields.Length != proposedFields.Length)
            {
                return true;
            }

            for (var fieldIndex = 0; fieldIndex < savedFields.Length; fieldIndex++)
            {
                if (savedFields[fieldIndex].CampoId != proposedFields[fieldIndex].CampoId
                    || !string.Equals(
                        savedFields[fieldIndex].Valor,
                        proposedFields[fieldIndex].Valor,
                        StringComparison.Ordinal)
                    || !string.Equals(
                        savedFields[fieldIndex].TextoMostrado,
                        proposedFields[fieldIndex].TextoMostrado,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private async Task<(bool Succeeded, byte[]? Bytes, string? Error)>
        ReadAndValidateActAsync(
            StageActUpload act,
            CancellationToken cancellationToken)
    {
        if (!string.Equals(
                Path.GetExtension(act.FileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            return (false, null, "El acta debe ser un archivo PDF.");
        }

        if (act.Size <= 0 || act.Size > _options.MaxActSizeBytes)
        {
            return (
                false,
                null,
                $"El acta debe pesar máximo {_options.MaxActSizeBytes / 1024 / 1024} MB.");
        }

        await using var buffer = new MemoryStream();
        await act.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.LongLength != act.Size
            || bytes.Length < 5
            || bytes[0] != (byte)'%'
            || bytes[1] != (byte)'P'
            || bytes[2] != (byte)'D'
            || bytes[3] != (byte)'F'
            || bytes[4] != (byte)'-')
        {
            return (false, null, "El archivo seleccionado no contiene un PDF válido.");
        }

        return (true, bytes, null);
    }

    private string ResolveActPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(_options.ResultActsDirectory))
        {
            throw new InvalidOperationException(
                "No se configuró StageDocuments:ResultActsDirectory.");
        }

        var root = Path.GetFullPath(_options.ResultActsDirectory);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(
                root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta del acta no es válida.");
        }

        return fullPath;
    }

    private static void TryDeleteFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // El registro deja de referenciar el archivo; se evita fallar la operación principal.
        }
        catch (UnauthorizedAccessException)
        {
            // El registro deja de referenciar el archivo; se evita fallar la operación principal.
        }
    }

    private string ResolveInstitutionalLogoPath()
    {
        var path = Path.IsPathRooted(_options.InstitutionalLogoPath)
            ? _options.InstitutionalLogoPath
            : Path.Combine(AppContext.BaseDirectory, _options.InstitutionalLogoPath);
        var resolved = Path.GetFullPath(path);
        if (!File.Exists(resolved))
        {
            throw new FileNotFoundException(
                "No se encontró el logo institucional configurado.",
                resolved);
        }

        return resolved;
    }

    private static string NormalizeCode(string value) =>
        value.Trim().ToUpperInvariant();

    private static string SafeFileSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value
            .Trim()
            .ToLowerInvariant()
            .Select(character => invalid.Contains(character) ? '-' : character)
            .ToArray());
    }

    private sealed record SelectionValidation(
        bool Succeeded,
        string? Error,
        IReadOnlyCollection<EvaluacionHojaVidaDetalle>? Details)
    {
        public static SelectionValidation Success(
            IReadOnlyCollection<EvaluacionHojaVidaDetalle> details) =>
            new(true, null, details);

        public static SelectionValidation Failure(string error) =>
            new(false, error, null);
    }

    private sealed record CalculatedEvaluation(
        IReadOnlyCollection<ResumeSelectionDto> Selections,
        IReadOnlyCollection<ResumeCategoryTotalDto> CategoryTotals,
        IReadOnlyCollection<ResumeAspectTotalDto> AspectTotals,
        decimal Total);
}
