using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed partial class StagePublicationService(
    ApplicationDbContext context,
    ICommissionScopeService commissionScope,
    IOptions<StageDocumentOptions> options,
    IConsolidatedActService consolidatedActs,
    IStageResultService minimumEvaluations,
    IResumeEvaluationService resumeEvaluations,
    IAcademicCompetencyService academicEvaluations) : IStagePublicationService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<IReadOnlyCollection<CallOptionDto>> GetCallsAsync(CancellationToken cancellationToken)
    {
        var calls = await context.Convocatorias
            .AsNoTracking()
            .OrderByDescending(item => item.codigo)
            .Select(item => new { item.codigo, item.nombre, item.fecha_inicio, item.fecha_fin })
            .ToListAsync(cancellationToken);

        return calls.Select(item => new CallOptionDto(
            item.codigo,
            item.nombre,
            DateOnly.FromDateTime(item.fecha_inicio),
            DateOnly.FromDateTime(item.fecha_fin))).ToArray();
    }

    public async Task<IReadOnlyCollection<StagePublicationDto>> GetStagesAsync(
        int callCode,
        CancellationToken cancellationToken)
    {
        var stages = await context.ConvocatoriasEtapa
            .AsNoTracking()
            .Include(item => item.TipoEtapa)
            .Where(item => item.CodigoConvocatoria == callCode)
            .OrderBy(item => item.Orden)
            .ToListAsync(cancellationToken);
        var stageIds = stages.Select(item => item.Id).ToArray();
        var documents = await context.DocumentosPublicacionEtapa
            .AsNoTracking()
            .Where(item => stageIds.Contains(item.ConvocatoriaEtapaId) && item.Activo && !item.EsPosteriorReclamaciones)
            .ToDictionaryAsync(item => item.ConvocatoriaEtapaId, cancellationToken);
        var latestCorrections = await context.RectificacionesResultadoEtapa
            .AsNoTracking()
            .Where(item => stageIds.Contains(item.ResultadoEtapa.ConvocatoriaEtapaId))
            .GroupBy(item => item.ResultadoEtapa.ConvocatoriaEtapaId)
            .Select(group => new { StageId = group.Key, CorrectedAt = group.Max(item => item.FechaRectificacion) })
            .ToDictionaryAsync(item => item.StageId, item => item.CorrectedAt, cancellationToken);
        var finalStage = stages.SingleOrDefault(stage => stage.CodigoTipoEtapa == StageCodes.FinalResults);
        var finalDocumentNeedsUpdate = false;
        if (finalStage is not null && documents.TryGetValue(finalStage.Id, out var finalDocument))
        {
            var saved = finalDocument.ResultadosFinalesJson is null ? null
                : JsonSerializer.Deserialize<Dictionary<string, PublicFinalResultDto>>(finalDocument.ResultadosFinalesJson);
            var current = await consolidatedActs.GetFinalResultsAsync(callCode, cancellationToken);
            finalDocumentNeedsUpdate = saved is null || saved.Count != current.Count
                || current.Any(pair => !saved.TryGetValue(pair.Key, out var value) || value != pair.Value);
        }

        var afterDocuments = await context.DocumentosPublicacionEtapa.AsNoTracking()
            .Where(x => stageIds.Contains(x.ConvocatoriaEtapaId) && x.Activo && x.EsPosteriorReclamaciones)
            .ToDictionaryAsync(x => x.ConvocatoriaEtapaId, cancellationToken);
        var mapped = new List<StagePublicationDto>();
        foreach (var stage in stages)
        {
            documents.TryGetValue(stage.Id, out var document);
            latestCorrections.TryGetValue(stage.Id, out var latestCorrection);
            afterDocuments.TryGetValue(stage.Id, out var afterDocument);
            var afterBlocked = stage.TipoEtapa.PermiteReclamacion
                ? await consolidatedActs.GetDefinitiveBlockedReasonAsync(stage.Id, cancellationToken) : null;
            mapped.Add(MapStage(
                stage,
                document,
                stage.CodigoTipoEtapa == StageCodes.FinalResults ? finalDocumentNeedsUpdate
                    : !stage.TipoEtapa.PermiteReclamacion && document is not null && latestCorrection > document.FechaCarga) with {
                AfterClaimsPublished = stage.ResultadosPosterioresPublicados,
                AfterClaimsPublishedAt = stage.FechaPublicacionPosteriores,
                AfterClaimsDocument = afterDocument is null ? null : new StageDocumentDto(afterDocument.Id,
                    afterDocument.NombreOriginal, afterDocument.Tamano, afterDocument.Version, afterDocument.FechaCarga),
                AfterClaimsBlockedReason = afterBlocked,
                AfterClaimsDocumentNeedsUpdate = afterDocument is not null && latestCorrection > afterDocument.FechaCarga
            });
        }
        return mapped;
    }

    public async Task<StageOperationResult> UpdateStageAsync(
        UpdateStagePublicationCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM convocatoria_etapa WHERE id = {command.StageId} FOR UPDATE", cancellationToken);
        var stage = await context.ConvocatoriasEtapa
            .Include(item => item.TipoEtapa)
            .SingleOrDefaultAsync(item => item.Id == command.StageId, cancellationToken);
        if (stage is null)
        {
            return StageOperationResult.Failure("No se encontró la etapa indicada.");
        }

        if (command.ClaimsEnabled && !stage.TipoEtapa.PermiteReclamacion)
        {
            return StageOperationResult.Failure("Esta etapa no permite reclamaciones.");
        }

        if (command.ClaimsEnabled
            && (!command.ClaimsStartAt.HasValue || !command.ClaimsEndAt.HasValue
                || command.ClaimsStartAt.Value >= command.ClaimsEndAt.Value))
        {
            return StageOperationResult.Failure("Debe configurar un rango válido de fecha y hora para las reclamaciones.");
        }

        var currentDocument = await context.DocumentosPublicacionEtapa
            .SingleOrDefaultAsync(item => item.ConvocatoriaEtapaId == stage.Id && item.Activo && !item.EsPosteriorReclamaciones, cancellationToken);
        if (command.ResultsPublished && currentDocument is null && command.ConsolidatedDocument is null)
        {
            return StageOperationResult.Failure("Debe cargar el PDF consolidado antes de publicar los resultados.");
        }

        ValidatedPdf? validatedPdf = null;
        string? newRelativePath = null;
        string? newAbsolutePath = null;
        if (command.ConsolidatedDocument is not null)
        {
            var validation = await PdfStorage.ValidateAsync(
                command.ConsolidatedDocument,
                _options.MaxPublicDocumentSizeBytes,
                cancellationToken);
            if (validation.Pdf is null)
            {
                return StageOperationResult.Failure(validation.Error!);
            }

            validatedPdf = validation.Pdf;
            var storedName = $"{Guid.NewGuid():N}.pdf";
            newRelativePath = Path.Combine(
                stage.CodigoConvocatoria.ToString(),
                PdfStorage.SafeSegment(stage.CodigoTipoEtapa),
                storedName);
            newAbsolutePath = PdfStorage.ResolvePath(
                _options.PublishedResultsDirectory,
                newRelativePath,
                nameof(StageDocumentOptions.PublishedResultsDirectory));
            Directory.CreateDirectory(Path.GetDirectoryName(newAbsolutePath)!);
            await File.WriteAllBytesAsync(newAbsolutePath, validatedPdf.Bytes, cancellationToken);
        }

        try
        {
            var wasPublished = stage.ResultadosPublicados;
            if (validatedPdf is not null)
            {
                if (currentDocument is not null)
                {
                    currentDocument.Activo = false;
                    await context.SaveChangesAsync(cancellationToken);
                }

                var nextVersion = await context.DocumentosPublicacionEtapa
                    .Where(item => item.ConvocatoriaEtapaId == stage.Id)
                    .Select(item => (int?)item.Version)
                    .MaxAsync(cancellationToken) ?? 0;
                context.DocumentosPublicacionEtapa.Add(new DocumentoPublicacionEtapa
                {
                    ConvocatoriaEtapaId = stage.Id,
                    NombreOriginal = validatedPdf.OriginalName,
                    NombreAlmacenado = Path.GetFileName(newRelativePath!),
                    RutaRelativa = newRelativePath!,
                    TipoContenido = "application/pdf",
                    Tamano = validatedPdf.Bytes.LongLength,
                    HashSha256 = validatedPdf.HashSha256,
                    Version = nextVersion + 1,
                    Activo = true,
                    UsuarioCargaId = command.UserId,
                    FechaCarga = DateTimeOffset.UtcNow,
                    ResultadosFinalesJson = stage.CodigoTipoEtapa == StageCodes.FinalResults
                        ? JsonSerializer.Serialize(await consolidatedActs.GetFinalResultsAsync(stage.CodigoConvocatoria, cancellationToken))
                        : null
                });
            }

            stage.ResultadosPublicados = command.ResultsPublished;
            if (command.ResultsPublished && (!wasPublished || validatedPdf is not null))
            {
                stage.FechaPublicacion = DateTimeOffset.UtcNow;
                stage.UsuarioPublicacionId = command.UserId;
            }
            else if (wasPublished && !command.ResultsPublished)
            {
                stage.FechaPublicacion = null;
                stage.UsuarioPublicacionId = command.UserId;
            }

            stage.ReclamacionesHabilitadas = stage.TipoEtapa.PermiteReclamacion && command.ClaimsEnabled;
            stage.FechaInicioReclamaciones = stage.TipoEtapa.PermiteReclamacion ? command.ClaimsStartAt : null;
            stage.FechaFinReclamaciones = stage.TipoEtapa.PermiteReclamacion ? command.ClaimsEndAt : null;
            stage.UsuarioConfiguracionReclamacionId = command.UserId;

            context.AuditoriasPublicacionEtapa.Add(new AuditoriaPublicacionEtapa
            {
                ConvocatoriaEtapaId = stage.Id,
                Accion = wasPublished == command.ResultsPublished
                    ? "ACTUALIZAR_CONFIGURACION"
                    : command.ResultsPublished ? "PUBLICAR" : "RETIRAR_PUBLICACION",
                Detalle = JsonSerializer.Serialize(new
                {
                    command.ResultsPublished,
                    command.ClaimsEnabled,
                    command.ClaimsStartAt,
                    command.ClaimsEndAt,
                    DocumentReplaced = validatedPdf is not null
                }),
                UsuarioId = command.UserId,
                Fecha = DateTimeOffset.UtcNow
            });

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return StageOperationResult.Success("La configuración de publicación fue guardada correctamente.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            if (newAbsolutePath is not null && File.Exists(newAbsolutePath))
            {
                File.Delete(newAbsolutePath);
            }
            throw;
        }
    }

    public async Task<IReadOnlyCollection<PublishedStageDocumentDto>> GetPublishedDocumentsAsync(
        CancellationToken cancellationToken)
    {
        return await (
            from document in context.DocumentosPublicacionEtapa.AsNoTracking()
            join stage in context.ConvocatoriasEtapa.AsNoTracking() on document.ConvocatoriaEtapaId equals stage.Id
            join type in context.TiposEtapa.AsNoTracking() on stage.CodigoTipoEtapa equals type.Codigo
            join call in context.Convocatorias.AsNoTracking() on stage.CodigoConvocatoria equals call.codigo
            where document.Activo && (document.EsPosteriorReclamaciones
                ? stage.ResultadosPosterioresPublicados && stage.FechaPublicacionPosteriores.HasValue
                : stage.ResultadosPublicados && stage.FechaPublicacion.HasValue)
            orderby call.codigo descending, stage.Orden
            select new PublishedStageDocumentDto(
                document.Id,
                call.codigo,
                call.nombre,
                type.Nombre,
                document.EsPosteriorReclamaciones ? stage.FechaPublicacionPosteriores!.Value : stage.FechaPublicacion!.Value,
                document.NombreOriginal,
                document.Tamano, stage.Id, document.EsPosteriorReclamaciones, type.PermiteReclamacion))
            .ToListAsync(cancellationToken);
    }

    public async Task<StageFileDownload?> GetPublishedDocumentAsync(
        long documentId,
        CancellationToken cancellationToken)
    {
        var document = await context.DocumentosPublicacionEtapa
            .AsNoTracking()
            .Where(item => item.Id == documentId && item.Activo && (item.EsPosteriorReclamaciones
                ? item.ConvocatoriaEtapa.ResultadosPosterioresPublicados
                : item.ConvocatoriaEtapa.ResultadosPublicados))
            .Select(item => new { item.RutaRelativa, item.NombreOriginal, item.TipoContenido })
            .SingleOrDefaultAsync(cancellationToken);
        if (document is null)
        {
            return null;
        }

        var fullPath = PdfStorage.ResolvePath(
            _options.PublishedResultsDirectory,
            document.RutaRelativa,
            nameof(StageDocumentOptions.PublishedResultsDirectory));
        return File.Exists(fullPath)
            ? new StageFileDownload(File.OpenRead(fullPath), document.TipoContenido, document.NombreOriginal)
            : null;
    }

    public async Task<IReadOnlyCollection<ManagedClaimDto>> GetClaimsAsync(
        long stageId,
        string? profileCode,
        CancellationToken cancellationToken)
    {
        var hasGlobalScope = commissionScope.HasGlobalScope;
        var commissionId = commissionScope.CurrentCommissionId;
        var normalizedProfileCode = string.IsNullOrWhiteSpace(profileCode)
            ? null
            : profileCode.Trim();
        return await (
            from claim in context.Reclamaciones.AsNoTracking()
            join registration in context.Inscripcion_Convocatorias.AsNoTracking()
                on claim.CodigoInscripcion equals registration.codigo
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            join profile in context.Perfiles.AsNoTracking()
                on registration.codigo_perfil equals profile.codigo
            where claim.ConvocatoriaEtapaId == stageId
                && (normalizedProfileCode == null
                    || registration.codigo_perfil == normalizedProfileCode)
                && (hasGlobalScope
                    || (commissionId.HasValue
                        && context.FacultadPerfil.Any(location =>
                            location.id_comision == commissionId.Value
                            && location.perfil == registration.codigo_perfil)))
            orderby profile.codigo, profile.nombre, claim.FechaRadicacion descending
            select new ManagedClaimDto(
                claim.Id,
                claim.Radicado,
                claim.ConvocatoriaEtapaId,
                claim.CodigoInscripcion,
                participant.nombres + " " + participant.apellidos,
                participant.identificacion,
                profile.codigo,
                profile.nombre,
                claim.Argumentacion,
                claim.Estado,
                claim.FechaRadicacion,
                claim.AdjuntoRutaRelativa != null,
                claim.AdjuntoNombreOriginal,
                claim.AdjuntoTamano,
                claim.Respuesta != null,
                claim.Respuesta != null ? claim.Respuesta.NombreOriginal : null,
                claim.Respuesta != null ? claim.Respuesta.FechaRespuesta : null,
                claim.SentidoRespuesta,
                claim.ObservacionRespuesta,
                claim.AutorizacionRectificacion != null ? claim.AutorizacionRectificacion.Estado : null,
                claim.AutorizacionRectificacion != null ? claim.AutorizacionRectificacion.FechaAutorizacion : null,
                claim.Rectificacion != null,
                claim.Rectificacion != null ? claim.Rectificacion.FechaRectificacion : null,
                claim.Rectificacion != null
                    ? claim.Rectificacion.DecisionNueva
                    : context.ResultadosEtapa
                        .Where(result => result.ConvocatoriaEtapaId == claim.ConvocatoriaEtapaId
                            && result.CodigoInscripcion == claim.CodigoInscripcion)
                        .Select(result => result.Decision)
                        .FirstOrDefault(),
                claim.Rectificacion != null
                    ? claim.Rectificacion.PuntajeNuevo
                    : context.ResultadosEtapa
                        .Where(result => result.ConvocatoriaEtapaId == claim.ConvocatoriaEtapaId
                            && result.CodigoInscripcion == claim.CodigoInscripcion)
                        .Select(result => result.Puntaje)
                        .FirstOrDefault(),
                claim.Rectificacion != null
                    ? claim.Rectificacion.ObservacionRectificacion
                    : context.ResultadosEtapa
                        .Where(result => result.ConvocatoriaEtapaId == claim.ConvocatoriaEtapaId
                            && result.CodigoInscripcion == claim.CodigoInscripcion)
                        .Select(result => result.Justificacion)
                        .FirstOrDefault(),
                claim.ConvocatoriaEtapa.TipoEtapa.RequierePuntaje))
            .ToListAsync(cancellationToken);
    }

    public async Task<StageFileDownload?> GetClaimAttachmentAsync(
        long claimId,
        CancellationToken cancellationToken)
    {
        var hasGlobalScope = commissionScope.HasGlobalScope;
        var commissionId = commissionScope.CurrentCommissionId;
        var attachment = await context.Reclamaciones
            .AsNoTracking()
            .Where(item => item.Id == claimId
                && item.AdjuntoRutaRelativa != null
                && (hasGlobalScope
                    || (commissionId.HasValue
                        && context.Inscripcion_Convocatorias.Any(registration =>
                            registration.codigo == item.CodigoInscripcion
                            && context.FacultadPerfil.Any(location =>
                                location.id_comision == commissionId.Value
                                && location.perfil == registration.codigo_perfil)))))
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
        long claimId,
        CancellationToken cancellationToken)
    {
        var hasGlobalScope = commissionScope.HasGlobalScope;
        var commissionId = commissionScope.CurrentCommissionId;
        var response = await context.RespuestasReclamacion
            .AsNoTracking()
            .Where(item =>
                item.ReclamacionId == claimId
                && item.Publicada
                && (hasGlobalScope
                    || (commissionId.HasValue
                        && context.Inscripcion_Convocatorias.Any(registration =>
                            registration.codigo == item.Reclamacion.CodigoInscripcion
                            && context.FacultadPerfil.Any(location =>
                                location.id_comision == commissionId.Value
                                && location.perfil == registration.codigo_perfil)))))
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

    public async Task<StageOperationResult> UploadClaimResponseAsync(
        long claimId,
        PdfUpload response,
        string responseOutcome,
        string responseObservation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var normalizedOutcome = (responseOutcome ?? string.Empty).Trim().ToUpperInvariant();
        if (!ClaimResponseOutcomes.IsValid(normalizedOutcome))
        {
            return StageOperationResult.Failure(
                "El sentido de la respuesta debe ser: prospera o no prospera.");
        }
        var normalizedObservation = (responseObservation ?? string.Empty).Trim();
        if (normalizedObservation.Length is < 10 or > 2000)
        {
            return StageOperationResult.Failure("La observación de la respuesta debe contener entre 10 y 2000 caracteres.");
        }

        var claim = await context.Reclamaciones
            .Include(item => item.Respuesta)
            .Include(item => item.ConvocatoriaEtapa)
            .SingleOrDefaultAsync(item => item.Id == claimId, cancellationToken);
        if (claim is null)
        {
            return StageOperationResult.Failure("No se encontró la reclamación.");
        }
        if (!commissionScope.CanAccessRegistration(claim.CodigoInscripcion))
        {
            return StageOperationResult.Failure("La reclamación no pertenece a la comisión asociada al usuario.");
        }
        if (claim.Respuesta is not null)
        {
            return StageOperationResult.Failure("La reclamación ya tiene una respuesta oficial publicada.");
        }

        var validation = await PdfStorage.ValidateAsync(response, _options.MaxPublicDocumentSizeBytes, cancellationToken);
        if (validation.Pdf is null)
        {
            return StageOperationResult.Failure(validation.Error!);
        }

        var storedName = $"{Guid.NewGuid():N}.pdf";
        var relativePath = Path.Combine(
            claim.ConvocatoriaEtapa.CodigoConvocatoria.ToString(),
            PdfStorage.SafeSegment(claim.ConvocatoriaEtapa.CodigoTipoEtapa),
            PdfStorage.SafeSegment(claim.Radicado),
            storedName);
        var absolutePath = PdfStorage.ResolvePath(
            _options.ClaimResponsesDirectory,
            relativePath,
            nameof(StageDocumentOptions.ClaimResponsesDirectory));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, validation.Pdf.Bytes, cancellationToken);

        try
        {
            var now = DateTimeOffset.UtcNow;
            claim.Respuesta = new RespuestaReclamacion
            {
                Reclamacion = claim,
                NombreOriginal = validation.Pdf.OriginalName,
                NombreAlmacenado = storedName,
                RutaRelativa = relativePath,
                TipoContenido = "application/pdf",
                Tamano = validation.Pdf.Bytes.LongLength,
                HashSha256 = validation.Pdf.HashSha256,
                UsuarioRespuestaId = userId,
                FechaRespuesta = now,
                Publicada = true,
                FechaPublicacion = now
            };
            claim.Estado = ClaimStatuses.Answered;
            claim.SentidoRespuesta = normalizedOutcome;
            claim.ObservacionRespuesta = normalizedObservation;
            claim.UsuarioDecisionRespuestaId = userId;
            claim.FechaDecisionRespuesta = now;
            claim.FechaActualizacion = now;
            await context.SaveChangesAsync(cancellationToken);
            return StageOperationResult.Success("La respuesta oficial fue publicada correctamente.");
        }
        catch
        {
            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
            throw;
        }
    }

    public async Task<StageOperationResult> AuthorizeResultCorrectionAsync(
        long claimId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var claim = await context.Reclamaciones
            .Include(item => item.Respuesta)
            .Include(item => item.AutorizacionRectificacion)
            .SingleOrDefaultAsync(item => item.Id == claimId, cancellationToken);
        if (claim?.Respuesta is null)
        {
            return StageOperationResult.Failure("La reclamación debe tener una respuesta oficial antes de autorizar la rectificación.");
        }
        if (!ClaimResponseOutcomes.AllowsCorrection(claim.SentidoRespuesta))
        {
            return StageOperationResult.Failure(
                "Solo las reclamaciones que prosperan total o parcialmente pueden autorizar una rectificación.");
        }
        if (claim.AutorizacionRectificacion is not null)
        {
            return StageOperationResult.Failure("La reclamación ya tiene una autorización de rectificación.");
        }

        var resultExists = await context.ResultadosEtapa.AsNoTracking().AnyAsync(item =>
            item.ConvocatoriaEtapaId == claim.ConvocatoriaEtapaId
            && item.CodigoInscripcion == claim.CodigoInscripcion,
            cancellationToken);
        if (!resultExists)
        {
            return StageOperationResult.Failure("No existe un resultado de etapa para rectificar.");
        }

        claim.AutorizacionRectificacion = new AutorizacionRectificacionResultado
        {
            Reclamacion = claim,
            Estado = ResultCorrectionAuthorizationStatuses.Authorized,
            UsuarioAutorizacionId = userId,
            FechaAutorizacion = DateTimeOffset.UtcNow
        };
        await context.SaveChangesAsync(cancellationToken);
        return StageOperationResult.Success("La rectificación del resultado fue autorizada para la comisión de unidad.");
    }

    public async Task<StageOperationResult> SetClaimResponseDecisionAsync(
        long claimId,
        string responseOutcome,
        string responseObservation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var claim = await context.Reclamaciones
            .Include(item => item.Respuesta)
            .SingleOrDefaultAsync(item => item.Id == claimId, cancellationToken);
        if (claim?.Respuesta is null)
        {
            return StageOperationResult.Failure("La reclamación aún no tiene una respuesta oficial cargada.");
        }
        if (!commissionScope.CanAccessRegistration(claim.CodigoInscripcion))
        {
            return StageOperationResult.Failure("La reclamación no pertenece a la comisión asociada al usuario.");
        }
        if (!string.IsNullOrWhiteSpace(claim.SentidoRespuesta))
        {
            return StageOperationResult.Failure("La decisión de la respuesta ya fue registrada.");
        }

        var outcome = (responseOutcome ?? string.Empty).Trim().ToUpperInvariant();
        if (!ClaimResponseOutcomes.IsValid(outcome))
        {
            return StageOperationResult.Failure(
                "El sentido de la respuesta debe ser: prospera o no prospera.");
        }
        var observation = (responseObservation ?? string.Empty).Trim();
        if (observation.Length is < 10 or > 2000)
        {
            return StageOperationResult.Failure("La observación de la respuesta debe contener entre 10 y 2000 caracteres.");
        }

        claim.SentidoRespuesta = outcome;
        claim.ObservacionRespuesta = observation;
        claim.UsuarioDecisionRespuestaId = userId;
        claim.FechaDecisionRespuesta = DateTimeOffset.UtcNow;
        claim.FechaActualizacion = claim.FechaDecisionRespuesta.Value;
        await context.SaveChangesAsync(cancellationToken);
        return StageOperationResult.Success("La decisión de la respuesta fue registrada correctamente.");
    }

    public async Task<StageOperationResult> CorrectClaimResultAsync(
        CorrectClaimResultCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM autorizacion_rectificacion_resultado WHERE reclamacion_id = {command.ClaimId} FOR UPDATE", cancellationToken);
        var claim = await context.Reclamaciones
            .Include(item => item.AutorizacionRectificacion)
            .Include(item => item.Rectificacion)
            .Include(item => item.ConvocatoriaEtapa)
                .ThenInclude(item => item.TipoEtapa)
            .SingleOrDefaultAsync(item => item.Id == command.ClaimId, cancellationToken);
        if (claim is null)
        {
            return StageOperationResult.Failure("No se encontró la reclamación.");
        }
        if (!commissionScope.CanAccessRegistration(claim.CodigoInscripcion))
        {
            return StageOperationResult.Failure("La reclamación no pertenece a la comisión asociada al usuario.");
        }
        if (!ClaimResponseOutcomes.AllowsCorrection(claim.SentidoRespuesta))
        {
            return StageOperationResult.Failure(
                "La reclamación no tiene una respuesta que prospere total o parcialmente.");
        }
        if (claim.AutorizacionRectificacion?.Estado != ResultCorrectionAuthorizationStatuses.Authorized)
        {
            return StageOperationResult.Failure("El Comité Central no ha autorizado esta rectificación o la autorización ya fue utilizada.");
        }
        if (claim.Rectificacion is not null)
        {
            return StageOperationResult.Failure("El resultado ya fue rectificado para esta reclamación.");
        }

        var originalEvaluation = await GetCorrectionEvaluationAsync(command.ClaimId, cancellationToken);
        if (originalEvaluation is null || command.Evaluation is null)
            return StageOperationResult.Failure("Abra el formulario de evaluación para realizar la corrección.");
        var correctedEvaluation = await CalculateCorrectedAsync(originalEvaluation, command.Evaluation, command.Observation?.Trim() ?? "", cancellationToken);
        if (correctedEvaluation is null)
            return StageOperationResult.Failure("Revise los requisitos, criterios o puntajes: la evaluación está incompleta o contiene valores no válidos.");
        command = command with {
            Decision = correctedEvaluation.Minimum?.Decision ?? correctedEvaluation.Resume?.Decision
                ?? correctedEvaluation.Academic!.Consolidation!.Decision,
            Score = correctedEvaluation.Resume?.TotalScore ?? correctedEvaluation.Academic?.Consolidation?.TotalScore
        };
        var decision = (command.Decision ?? string.Empty).Trim().ToUpperInvariant();
        if (decision is not StageDecisions.Admitted and not StageDecisions.NotAdmitted)
        {
            return StageOperationResult.Failure("El nuevo resultado debe ser ADMITIDO o NO_ADMITIDO.");
        }
        if (claim.ConvocatoriaEtapa.TipoEtapa.RequierePuntaje
            && (!command.Score.HasValue || command.Score.Value is < 0 or > 100))
        {
            return StageOperationResult.Failure("Debe registrar un puntaje entre 0 y 100 para esta etapa.");
        }
        if (!claim.ConvocatoriaEtapa.TipoEtapa.RequierePuntaje && command.Score.HasValue)
        {
            return StageOperationResult.Failure("Esta etapa no admite puntaje.");
        }
        var observation = (command.Observation ?? string.Empty).Trim();
        if (observation.Length is < 10 or > 2000)
        {
            return StageOperationResult.Failure("La observación de la rectificación debe contener entre 10 y 2000 caracteres.");
        }

        var result = await context.ResultadosEtapa
            .Include(item => item.Rectificacion)
            .SingleOrDefaultAsync(item =>
                item.ConvocatoriaEtapaId == claim.ConvocatoriaEtapaId
                && item.CodigoInscripcion == claim.CodigoInscripcion,
                cancellationToken);
        if (result is null)
        {
            return StageOperationResult.Failure("No existe un resultado de etapa para rectificar.");
        }
        if (result.Rectificacion is not null)
        {
            return StageOperationResult.Failure("El resultado ya cuenta con una rectificación vigente.");
        }
        var detailChanged = JsonSerializer.Serialize((object?)originalEvaluation.Minimum?.Requirements
                ?? (object?)originalEvaluation.Resume?.Selections ?? originalEvaluation.Academic?.Consolidation?.Items)
            != JsonSerializer.Serialize((object?)correctedEvaluation.Minimum?.Requirements
                ?? (object?)correctedEvaluation.Resume?.Selections ?? correctedEvaluation.Academic?.Consolidation?.Items);
        if (!detailChanged && result.Decision == decision
            && result.Puntaje == command.Score
            && string.Equals(result.Justificacion.Trim(), observation, StringComparison.Ordinal))
        {
            return StageOperationResult.Failure("La rectificación debe modificar el resultado, el puntaje o la observación.");
        }

        var now = DateTimeOffset.UtcNow;
        context.RectificacionesResultadoEtapa.Add(new RectificacionResultadoEtapa
        {
            EvaluacionOriginalJson = JsonSerializer.Serialize(originalEvaluation),
            EvaluacionCorregidaJson = JsonSerializer.Serialize(correctedEvaluation),
            ResultadoEtapa = result,
            Reclamacion = claim,
            DecisionOriginal = result.Decision,
            PuntajeOriginal = result.Puntaje,
            JustificacionOriginal = result.Justificacion,
            DecisionNueva = decision,
            PuntajeNuevo = claim.ConvocatoriaEtapa.TipoEtapa.RequierePuntaje ? command.Score : null,
            ObservacionRectificacion = observation,
            UsuarioRectificacionId = command.UserId,
            FechaRectificacion = now
        });
        claim.AutorizacionRectificacion.Estado = ResultCorrectionAuthorizationStatuses.Used;
        claim.AutorizacionRectificacion.UsuarioUsoId = command.UserId;
        claim.AutorizacionRectificacion.FechaUso = now;
        claim.FechaActualizacion = now;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return StageOperationResult.Success("El resultado fue rectificado y ya está disponible en la consulta pública.");
    }

    private static StagePublicationDto MapStage(
        ConvocatoriaEtapa stage,
        DocumentoPublicacionEtapa? document,
        bool consolidatedDocumentNeedsUpdate) =>
        new(
            stage.Id,
            stage.CodigoConvocatoria,
            stage.CodigoTipoEtapa,
            stage.TipoEtapa.Nombre,
            stage.Orden,
            stage.ResultadosPublicados,
            stage.FechaPublicacion,
            stage.TipoEtapa.PermiteReclamacion,
            stage.ReclamacionesHabilitadas,
            stage.FechaInicioReclamaciones,
            stage.FechaFinReclamaciones,
            document is null
                ? null
                : new StageDocumentDto(
                    document.Id,
                    document.NombreOriginal,
                    document.Tamano,
                    document.Version,
                    document.FechaCarga),
            consolidatedDocumentNeedsUpdate);
}
