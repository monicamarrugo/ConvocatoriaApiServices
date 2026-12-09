using System.Security.Cryptography;
using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class PublicResultsService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options) : IPublicResultsService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<PublicResultsDashboardDto?> AuthenticateAsync(
        string registrationCode,
        string email,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var credentialsMatch = await (
            from registration in context.Inscripcion_Convocatorias.AsNoTracking()
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            where registration.codigo == code
                && participant.email.ToUpper() == normalizedEmail
            select registration.codigo)
            .AnyAsync(cancellationToken);

        return credentialsMatch
            ? await GetDashboardAsync(code, cancellationToken)
            : null;
    }

    public async Task<PublicResultsDashboardDto?> GetDashboardAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var applicant = await (
            from registration in context.Inscripcion_Convocatorias.AsNoTracking()
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            join profile in context.Perfiles.AsNoTracking()
                on registration.codigo_perfil equals profile.codigo
            join call in context.Convocatorias.AsNoTracking()
                on registration.codigo_convocatoria equals call.codigo
            where registration.codigo == code
            select new ApplicantResultSummaryDto(
                registration.codigo,
                participant.nombres + " " + participant.apellidos,
                participant.identificacion,
                profile.codigo,
                profile.nombre,
                call.codigo,
                call.nombre))
            .SingleOrDefaultAsync(cancellationToken);
        if (applicant is null)
        {
            return null;
        }

        var stages = await context.ConvocatoriasEtapa
            .AsNoTracking()
            .Include(item => item.TipoEtapa)
            .Where(item =>
                item.CodigoConvocatoria == applicant.CallCode
                && (StageCodes.CompetitionStages.Contains(item.CodigoTipoEtapa)
                    || item.CodigoTipoEtapa == StageCodes.FinalResults))
            .OrderBy(item => item.Orden)
            .ToListAsync(cancellationToken);
        var stageIds = stages.Select(item => item.Id).ToArray();
        var results = await context.ResultadosEtapa
            .AsNoTracking()
            .Include(item => item.Rectificacion)
            .Where(item => item.CodigoInscripcion == code && stageIds.Contains(item.ConvocatoriaEtapaId))
            .ToDictionaryAsync(item => item.ConvocatoriaEtapaId, cancellationToken);
        var claims = await context.Reclamaciones
            .AsNoTracking()
            .Include(item => item.Respuesta)
            .Where(item => item.CodigoInscripcion == code && stageIds.Contains(item.ConvocatoriaEtapaId))
            .ToDictionaryAsync(item => item.ConvocatoriaEtapaId, cancellationToken);

        var resumeStage = stages.SingleOrDefault(item =>
            item.CodigoTipoEtapa == StageCodes.ResumeEvaluation);
        var resumeEvaluation = (resumeStage?.ResultadosPublicados == true || resumeStage?.ResultadosPosterioresPublicados == true)
            && results.ContainsKey(resumeStage.Id)
            ? await context.EvaluacionesHojaVida
                .AsNoTracking()
                .Include(item => item.Rubrica)
                    .ThenInclude(item => item.Aspectos)
                    .ThenInclude(item => item.Categorias)
                .Include(item => item.Detalles)
                .SingleOrDefaultAsync(item => item.CodigoInscripcion == code, cancellationToken)
            : null;
        var resumeBreakdown = resumeEvaluation is null
            ? null
            : MapResumeBreakdown(resumeEvaluation);

        var minimumStage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.MinimumRequirements);
        var minimumRequirements = (minimumStage?.ResultadosPublicados == true || minimumStage?.ResultadosPosterioresPublicados == true) && results.ContainsKey(minimumStage.Id)
            ? await LoadMinimumRequirementsAsync(code, cancellationToken) : null;
        var academicStage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.AcademicCompetencies);
        var academicBreakdown = (academicStage?.ResultadosPublicados == true || academicStage?.ResultadosPosterioresPublicados == true) && results.ContainsKey(academicStage.Id)
            ? await LoadAcademicBreakdownAsync(code, academicStage.RubricaCompetenciaId, cancellationToken) : null;
        var finalStage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.FinalResults);
        PublicFinalResultDto? finalResult = null;
        if ((finalStage?.ResultadosPublicados == true || finalStage?.ResultadosPosterioresPublicados == true))
        {
            var snapshot = await context.DocumentosPublicacionEtapa.AsNoTracking()
                .Where(item => item.ConvocatoriaEtapaId == finalStage.Id && item.Activo)
                .Select(item => item.ResultadosFinalesJson).SingleOrDefaultAsync(cancellationToken);
            if (snapshot is not null)
                finalResult = JsonSerializer.Deserialize<Dictionary<string, PublicFinalResultDto>>(snapshot)?.GetValueOrDefault(code);
        }

        if ((resumeStage?.ResultadosPublicados == true || resumeStage?.ResultadosPosterioresPublicados == true) && results.ContainsKey(resumeStage.Id))
        {
            var corrected = (await CorrectedEvaluation.LoadAsync(context, code, StageCodes.ResumeEvaluation, cancellationToken, publishedOnly: true))?.Resume;
            if (corrected is not null)
                resumeBreakdown = new PublicResumeScoreBreakdownDto(corrected.TotalScore,
                    corrected.Rubric.Aspects.OrderBy(x => x.Order).Select(a =>
                        new PublicResumeAspectScoreDto(a.Code, a.Name, a.Order,
                            corrected.AspectTotals.Single(x => x.AspectCode == a.Code).Score, a.MaximumScore,
                            a.Categories.OrderBy(x => x.Order).Select(c => new PublicResumeCategoryScoreDto(
                                c.Code, c.Name, c.Order, corrected.CategoryTotals.Single(x => x.CategoryCode == c.Code).Score,
                                c.CategoryMaximum)).ToArray())).ToArray());
        }
        var now = DateTimeOffset.UtcNow;
        var publicStages = stages.Select(stage =>
        {
            results.TryGetValue(stage.Id, out var result);
            claims.TryGetValue(stage.Id, out var claim);
            var availability = GetClaimAvailability(stage, result is not null, claim is not null, now);
            var publishedResult = (stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados) ? result : null;
            if (stage.CodigoTipoEtapa == StageCodes.AcademicCompetencies && academicBreakdown is null)
                publishedResult = null;
            var publishedCorrection = stage.ResultadosPosterioresPublicados ? publishedResult?.Rectificacion : null;
            var effectiveDecision = publishedCorrection?.DecisionNueva ?? publishedResult?.Decision;
            var effectiveScore = publishedCorrection?.PuntajeNuevo ?? publishedResult?.Puntaje;
            var effectiveJustification = publishedCorrection?.ObservacionRectificacion
                ?? publishedResult?.Justificacion;
            var status = !(stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados)
                ? "PENDIENTE_PUBLICACION"
                : publishedResult is null ? "PENDIENTE" : effectiveDecision ?? "PENDIENTE";
            if (stage.CodigoTipoEtapa == StageCodes.FinalResults && (stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados))
            {
                effectiveDecision = finalResult?.Decision;
                effectiveScore = finalResult?.Total;
                status = finalResult?.Decision ?? "PENDIENTE";
            }

            return new PublicStageResultDto(
                stage.Id,
                stage.CodigoTipoEtapa,
                stage.TipoEtapa.Nombre,
                stage.Orden,
                stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados,
                status,
                effectiveDecision,
                effectiveScore,
                effectiveJustification,
                (stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados) ? stage.FechaPublicacionPosteriores ?? stage.FechaPublicacion : null,
                (stage.CodigoTipoEtapa is StageCodes.ResumeEvaluation or StageCodes.AcademicCompetencies)
                    && effectiveScore < FinalResultsCalculation.MinimumScore
                    ? "No continúa en el concurso." : null,
                stage.TipoEtapa.PermiteReclamacion,
                availability.CanFile,
                availability.Message,
                (stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados) ? stage.FechaInicioReclamaciones : null,
                (stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados) ? stage.FechaFinReclamaciones : null,
                claim is null ? null : MapClaim(claim, stage.ResultadosPosterioresPublicados),
                publishedCorrection is not null,
                publishedCorrection?.FechaRectificacion,
                stage.CodigoTipoEtapa == StageCodes.ResumeEvaluation ? resumeBreakdown : null,
                stage.CodigoTipoEtapa == StageCodes.MinimumRequirements ? minimumRequirements : null,
                stage.CodigoTipoEtapa == StageCodes.AcademicCompetencies ? academicBreakdown : null,
                stage.CodigoTipoEtapa == StageCodes.FinalResults ? finalResult : null);
        }).ToArray();

        return new PublicResultsDashboardDto(applicant, publicStages);
    }

    private async Task<IReadOnlyCollection<PublicMinimumRequirementDto>> LoadMinimumRequirementsAsync(
        string code, CancellationToken cancellationToken)
    {
        var corrected = (await CorrectedEvaluation.LoadAsync(context, code, StageCodes.MinimumRequirements, cancellationToken, publishedOnly: true))?.Minimum;
        if (corrected is not null) return corrected.Requirements.Select(x =>
            new PublicMinimumRequirementDto(x.DocumentCode, x.DocumentName, x.Outcome, x.Observation)).ToArray();
        var saved = await context.Inscripcion_DocumentoMinimo.AsNoTracking()
            .Where(item => item.codigo_inscripcion == code).ToListAsync(cancellationToken);
        var byCode = saved.GroupBy(item => item.codigo_documento)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.id).First());
        var types = await context.Tipo_DocumentoMinimo.AsNoTracking().Where(item => item.activo)
            .OrderBy(item => item.orden).ThenBy(item => item.codigo_documento).ToListAsync(cancellationToken);
        return types.Select(type =>
        {
            byCode.TryGetValue(type.codigo_documento, out var item);
            return new PublicMinimumRequirementDto(type.codigo_documento, type.nombre_documento,
                StageResultService.GetRequirementOutcome(item), item?.observacion);
        }).ToArray();
    }

    private async Task<PublicAcademicBreakdownDto?> LoadAcademicBreakdownAsync(
        string code, long? rubricId, CancellationToken cancellationToken)
    {
        var corrected = (await CorrectedEvaluation.LoadAsync(context, code, StageCodes.AcademicCompetencies, cancellationToken, publishedOnly: true))?.Academic;
        if (corrected?.Consolidation is { } current)
            return new PublicAcademicBreakdownDto(current.TotalScore, corrected.Rubric.Items.OrderBy(x => x.Order)
                .Select(x => { var score = current.Items.Single(i => i.ItemCode == x.Code);
                    return new PublicAcademicItemDto(x.Code, x.Name, x.Type, x.Weight, score.AverageScore, score.AverageWeightedScore);
                }).ToArray());
        var consolidation = await context.Evaluacion_Competencia_Consolidado.AsNoTracking()
            .SingleOrDefaultAsync(item => item.codigo_inscripcion == code && item.vigente, cancellationToken);
        if (consolidation?.total_ponderado is null || rubricId is null) return null;
        var count = await context.Evaluacion_Competencia.AsNoTracking()
            .CountAsync(item => item.codigo_inscripcion == code, cancellationToken);
        if (count == 0 || consolidation.cantidad_evaluadores != count) return null;
        var rubric = await context.RubricasCompetenciaAcademica.AsNoTracking().Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == rubricId, cancellationToken);
        if (rubric is null) return null;
        var averages = await context.Detalle_Evaluacion.AsNoTracking()
            .Where(item => item.Evaluacion_Competencia.codigo_inscripcion == code && item.rubrica_item_id != null)
            .GroupBy(item => item.rubrica_item_id!.Value)
            .Select(group => new { Id = group.Key, Count = group.Count(),
                Score = group.Average(item => (decimal)item.calificacionObtenida),
                Contribution = group.Average(item => item.calificacionPonderada) })
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (rubric.Items.Any(item => !averages.TryGetValue(item.Id, out var value) || value.Count != count)) return null;
        return new PublicAcademicBreakdownDto(consolidation.total_ponderado.Value,
            rubric.Items.OrderBy(item => item.Orden).Select(item => new PublicAcademicItemDto(
                item.Codigo, item.Nombre, item.Tipo, item.Peso,
                Math.Round(averages[item.Id].Score, 4), Math.Round(averages[item.Id].Contribution, 4))).ToArray());
    }

    public async Task<StageOperationResult> CreateClaimAsync(
        CreateClaimCommand command,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(command.RegistrationCode);
        var argument = command.Argument.Trim();
        if (argument.Length is < 10 or > 5000)
        {
            return StageOperationResult.Failure("La argumentación debe contener entre 10 y 5000 caracteres.");
        }

        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == code)
            .Select(item => new { item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No fue posible validar la inscripción.");
        }

        var stage = await context.ConvocatoriasEtapa
            .Include(item => item.TipoEtapa)
            .SingleOrDefaultAsync(item =>
                item.Id == command.StageId
                && item.CodigoConvocatoria == registration.codigo_convocatoria,
                cancellationToken);
        if (stage is null)
        {
            return StageOperationResult.Failure("La etapa indicada no pertenece a la convocatoria.");
        }

        var hasResult = await context.ResultadosEtapa
            .AsNoTracking()
            .AnyAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == code,
                cancellationToken);
        var hasClaim = await context.Reclamaciones
            .AsNoTracking()
            .AnyAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == code,
                cancellationToken);
        var availability = GetClaimAvailability(stage, hasResult, hasClaim, DateTimeOffset.UtcNow);
        if (!availability.CanFile)
        {
            return StageOperationResult.Failure(availability.Message ?? "La etapa no está habilitada para reclamaciones.");
        }

        ValidatedPdf? attachmentPdf = null;
        if (command.Attachment is not null)
        {
            var attachmentValidation = await PdfStorage.ValidateAsync(
                command.Attachment,
                _options.MaxPublicDocumentSizeBytes,
                cancellationToken, applicantUpload: true);
            if (attachmentValidation.Pdf is null)
            {
                return StageOperationResult.Failure(attachmentValidation.Error!);
            }
            attachmentPdf = attachmentValidation.Pdf;
        }

        var now = DateTimeOffset.UtcNow;
        var filingNumber = GenerateFilingNumber(now);
        string? attachmentAbsolutePath = null;
        string? attachmentRelativePath = null;
        string? attachmentStoredName = null;
        if (attachmentPdf is not null)
        {
            attachmentStoredName = $"{Guid.NewGuid():N}.pdf";
            attachmentRelativePath = Path.Combine(
                stage.CodigoConvocatoria.ToString(),
                PdfStorage.SafeSegment(stage.CodigoTipoEtapa),
                PdfStorage.SafeSegment(filingNumber),
                "adjunto-aspirante",
                attachmentStoredName);
            attachmentAbsolutePath = PdfStorage.ResolvePath(
                _options.ClaimResponsesDirectory,
                attachmentRelativePath,
                nameof(StageDocumentOptions.ClaimResponsesDirectory));
            Directory.CreateDirectory(Path.GetDirectoryName(attachmentAbsolutePath)!);
            await File.WriteAllBytesAsync(
                attachmentAbsolutePath,
                attachmentPdf.Bytes,
                cancellationToken);
        }

        context.Reclamaciones.Add(new Reclamacion
        {
            Radicado = filingNumber,
            ConvocatoriaEtapaId = stage.Id,
            CodigoInscripcion = code,
            Argumentacion = argument,
            AdjuntoNombreOriginal = attachmentPdf?.OriginalName,
            AdjuntoNombreAlmacenado = attachmentStoredName,
            AdjuntoRutaRelativa = attachmentRelativePath,
            AdjuntoTipoContenido = attachmentPdf is null ? null : "application/pdf",
            AdjuntoTamano = attachmentPdf?.Bytes.LongLength,
            AdjuntoHashSha256 = attachmentPdf?.HashSha256,
            Estado = ClaimStatuses.Filed,
            FechaRadicacion = now,
            FechaActualizacion = now
        });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return StageOperationResult.Success("La reclamación fue radicada correctamente.");
        }
        catch (DbUpdateException)
        {
            if (attachmentAbsolutePath is not null && File.Exists(attachmentAbsolutePath))
            {
                File.Delete(attachmentAbsolutePath);
            }
            return StageOperationResult.Failure("Ya existe una reclamación para esta inscripción y etapa.");
        }
        catch
        {
            if (attachmentAbsolutePath is not null && File.Exists(attachmentAbsolutePath))
            {
                File.Delete(attachmentAbsolutePath);
            }
            throw;
        }
    }

    public async Task<StageFileDownload?> GetClaimAttachmentAsync(
        string registrationCode,
        long claimId,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var attachment = await context.Reclamaciones
            .AsNoTracking()
            .Where(item => item.Id == claimId
                && item.CodigoInscripcion == code
                && item.AdjuntoRutaRelativa != null)
            .Select(item => new
            {
                item.AdjuntoRutaRelativa,
                item.AdjuntoNombreOriginal,
                item.AdjuntoTipoContenido
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (attachment?.AdjuntoRutaRelativa is null)
        {
            return null;
        }

        var fullPath = PdfStorage.ResolvePath(
            _options.ClaimResponsesDirectory,
            attachment.AdjuntoRutaRelativa,
            nameof(StageDocumentOptions.ClaimResponsesDirectory));
        return File.Exists(fullPath)
            ? new StageFileDownload(
                File.OpenRead(fullPath),
                attachment.AdjuntoTipoContenido ?? "application/pdf",
                attachment.AdjuntoNombreOriginal ?? "adjunto-reclamacion.pdf")
            : null;
    }

    public async Task<StageFileDownload?> GetClaimResponseAsync(
        string registrationCode,
        long claimId,
        CancellationToken cancellationToken)
    {
        var code = NormalizeCode(registrationCode);
        var response = await context.RespuestasReclamacion
            .AsNoTracking()
            .Where(item =>
                item.ReclamacionId == claimId
                && item.Publicada
                && item.Reclamacion.ConvocatoriaEtapa.ResultadosPosterioresPublicados
                && item.Reclamacion.CodigoInscripcion == code)
            .Select(item => new { item.RutaRelativa, item.NombreOriginal, item.TipoContenido })
            .SingleOrDefaultAsync(cancellationToken);
        if (response is null)
        {
            return null;
        }

        var fullPath = PdfStorage.ResolvePath(
            _options.ClaimResponsesDirectory,
            response.RutaRelativa,
            nameof(StageDocumentOptions.ClaimResponsesDirectory));
        return File.Exists(fullPath)
            ? new StageFileDownload(File.OpenRead(fullPath), response.TipoContenido, response.NombreOriginal)
            : null;
    }

    private static (bool CanFile, string? Message) GetClaimAvailability(
        ConvocatoriaEtapa stage,
        bool hasResult,
        bool hasClaim,
        DateTimeOffset now)
    {
        if (hasClaim)
        {
            return (false, "Ya existe una reclamación radicada para esta etapa.");
        }
        if (!(stage.ResultadosPublicados || stage.ResultadosPosterioresPublicados))
        {
            return (false, "Los resultados de esta etapa aún no han sido publicados.");
        }
        if (!hasResult)
        {
            return (false, "No existe un resultado publicado para esta inscripción.");
        }
        if (!stage.TipoEtapa.PermiteReclamacion)
        {
            return (false, "Esta etapa no admite reclamaciones.");
        }
        if (stage.FechaPublicacionPosteriores.HasValue)
        {
            return (false, "El proceso de reclamaciones de esta etapa ha finalizado.");
        }
        if (!stage.ReclamacionesHabilitadas)
        {
            return (false, "Las reclamaciones están deshabilitadas para esta etapa.");
        }
        if (!stage.FechaInicioReclamaciones.HasValue || !stage.FechaFinReclamaciones.HasValue)
        {
            return (false, "El periodo de reclamaciones no está configurado.");
        }
        if (now < stage.FechaInicioReclamaciones.Value)
        {
            return (false, "El periodo de reclamaciones aún no ha iniciado.");
        }
        if (now > stage.FechaFinReclamaciones.Value)
        {
            return (false, "El periodo de reclamaciones ha finalizado.");
        }
        return (true, null);
    }

    private static PublicClaimResponseDto MapClaim(Reclamacion claim, bool afterClaimsPublished) =>
        new(
            claim.Id,
            claim.Radicado,
            afterClaimsPublished ? claim.Estado : ClaimStatuses.Filed,
            claim.Argumentacion,
            claim.FechaRadicacion,
            claim.AdjuntoRutaRelativa != null,
            claim.AdjuntoNombreOriginal,
            claim.AdjuntoTamano,
            afterClaimsPublished && claim.Respuesta?.Publicada == true,
            afterClaimsPublished && claim.Respuesta?.Publicada == true ? claim.Respuesta.NombreOriginal : null,
            afterClaimsPublished && claim.Respuesta?.Publicada == true ? claim.Respuesta.FechaRespuesta : null,
            afterClaimsPublished && claim.Respuesta?.Publicada == true ? claim.SentidoRespuesta : null);

    private static PublicResumeScoreBreakdownDto MapResumeBreakdown(EvaluacionHojaVida evaluation)
    {
        var scoresByCategory = evaluation.Detalles
            .GroupBy(item => item.CategoriaId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.PuntajeAsignado));

        var aspects = evaluation.Rubrica.Aspectos
            .OrderBy(item => item.Orden)
            .Select(aspect =>
            {
                var categories = aspect.Categorias
                    .OrderBy(item => item.Orden)
                    .Select(category => new PublicResumeCategoryScoreDto(
                        category.Codigo,
                        category.Nombre,
                        category.Orden,
                        Math.Min(
                            scoresByCategory.GetValueOrDefault(category.Id),
                            category.PuntajeMaximoCategoria),
                        category.PuntajeMaximoCategoria))
                    .ToArray();
                return new PublicResumeAspectScoreDto(
                    aspect.Codigo,
                    aspect.Nombre,
                    aspect.Orden,
                    Math.Min(categories.Sum(item => item.Score), aspect.PuntajeMaximo),
                    aspect.PuntajeMaximo,
                    categories);
            })
            .ToArray();

        return new PublicResumeScoreBreakdownDto(evaluation.PuntajeTotal, aspects);
    }

    private static string NormalizeCode(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    private static string GenerateFilingNumber(DateTimeOffset now) =>
        $"REC-{now:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(5))}";
}
