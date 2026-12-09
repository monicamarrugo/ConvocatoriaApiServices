using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class ConsolidatedActService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options,
    ICommissionScopeService commissionScope) : IConsolidatedActService
{
    private static readonly string[] ManagedStageCodes =
    [
        StageCodes.MinimumRequirements,
        StageCodes.PsychologicalTest,
        StageCodes.ResumeEvaluation,
        StageCodes.AcademicCompetencies,
        StageCodes.FinalResults
    ];

    private readonly StageDocumentOptions _options = options.Value;

    private IQueryable<ConvocatoriaServices.Models.Inscripcion_Convocatoria> ScopedRegistrations()
    {
        var registrations = context.Inscripcion_Convocatorias.AsNoTracking();
        if (commissionScope.HasGlobalScope) return registrations;
        var commissionId = commissionScope.CurrentCommissionId;
        if (!commissionId.HasValue || !commissionScope.CanAccessCommission(commissionId.Value))
            return registrations.Where(item => false);
        return registrations.Where(item => context.FacultadPerfil.Any(profile =>
            profile.id_comision == commissionId.Value && profile.perfil == item.codigo_perfil));
    }

    public async Task<IReadOnlyCollection<ConsolidatedActCallDto>> GetCallsAsync(
        CancellationToken cancellationToken)
    {
        var calls = await context.Convocatorias
            .AsNoTracking()
            .OrderByDescending(item => item.codigo)
            .Select(item => new { item.codigo, item.nombre, item.fecha_inicio, item.fecha_fin })
            .ToListAsync(cancellationToken);

        return calls.Select(item => new ConsolidatedActCallDto(
            item.codigo,
            item.nombre,
            DateOnly.FromDateTime(item.fecha_inicio),
            DateOnly.FromDateTime(item.fecha_fin))).ToArray();
    }

    public async Task<ConsolidatedActDashboardDto?> GetDashboardAsync(
        int callCode,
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
            .Include(item => item.TipoEtapa)
            .Where(item => item.CodigoConvocatoria == callCode
                && (ManagedStageCodes.Contains(item.CodigoTipoEtapa)
                    || item.CodigoTipoEtapa == StageCodes.PsychologicalTest))
            .OrderBy(item => item.Orden)
            .ToListAsync(cancellationToken);

        var result = new List<ConsolidatedActStageDto>();
        foreach (var stage in stages)
        {
            var snapshot = await BuildSnapshotAsync(stage, cancellationToken);
            var individualActs = snapshot.Select(MapIndividualAct).ToArray();
            if (stage.CodigoTipoEtapa == StageCodes.PsychologicalTest)
            {
                var codes = individualActs.Select(item => item.RegistrationCode).ToArray();
                var reports = await context.Set<InformePsicologico>().AsNoTracking()
                    .Where(item => codes.Contains(item.CodigoInscripcion))
                    .ToDictionaryAsync(item => item.CodigoInscripcion, item => item.NombreOriginal, cancellationToken);
                individualActs = individualActs.Select(item => item with {
                    PsychologicalReportFileName = reports.GetValueOrDefault(item.RegistrationCode)
                }).ToArray();
            }
            var applicableCount = stage.CodigoTipoEtapa == StageCodes.FinalResults
                ? snapshot.Count : await GetApplicableCountAsync(stage, cancellationToken);
            var resultCount = snapshot.Count(item => item.Decision != "PENDIENTE");
            var pendingCount = Math.Max(0, applicableCount - resultCount);
            var sourceHash = ComputeSourceHash(snapshot, applicableCount, stage.CodigoTipoEtapa);
            var latest = !commissionScope.HasGlobalScope ? null : await context.ActasConsolidadasEtapa
                .AsNoTracking()
                .Where(item => item.ConvocatoriaEtapaId == stage.Id && !item.EsDefinitiva)
                .OrderByDescending(item => item.Version)
                .Select(item => new ConsolidatedActVersionDto(
                    item.Id,
                    item.Version,
                    item.NombreGenerado,
                    item.CantidadResultados,
                    item.CantidadPendientes,
                    item.FechaGeneracion,
                    item.RutaFirmada != null,
                    item.NombreFirmado,
                    item.FechaCargaFirmado,
                    item.HashFuente != sourceHash))
                .FirstOrDefaultAsync(cancellationToken);

            var definitiveSupported = SupportsDefinitive(stage.CodigoTipoEtapa);
            var blocked = definitiveSupported ? await DefinitiveBlockedReasonAsync(stage, cancellationToken) : null;
            var definitiveVersion = !commissionScope.HasGlobalScope || !definitiveSupported ? null :
                await context.ActasConsolidadasEtapa.AsNoTracking()
                    .Where(x => x.ConvocatoriaEtapaId == stage.Id && x.EsDefinitiva)
                    .OrderByDescending(x => x.Version)
                    .Select(x => new ConsolidatedActVersionDto(x.Id, x.Version, x.NombreGenerado,
                        x.CantidadResultados, x.CantidadPendientes, x.FechaGeneracion, x.RutaFirmada != null,
                        x.NombreFirmado, x.FechaCargaFirmado, x.HashFuente != sourceHash || blocked != null))
                    .FirstOrDefaultAsync(cancellationToken);
            result.Add(new ConsolidatedActStageDto(
                stage.Id,
                stage.CodigoTipoEtapa,
                stage.TipoEtapa.Nombre,
                stage.Orden,
                commissionScope.HasGlobalScope && HasInstitutionalFormat(stage.CodigoTipoEtapa),
                commissionScope.HasGlobalScope ? FormatAvailabilityMessage(stage.CodigoTipoEtapa) : null,
                applicableCount,
                resultCount,
                pendingCount,
                latest,
                individualActs, definitiveSupported && blocked is null, blocked, definitiveVersion));
        }

        return new ConsolidatedActDashboardDto(call.codigo, call.nombre, result);
    }

    public async Task<StageFileDownload?> GetIndividualActAsync(
        long actId,
        CancellationToken cancellationToken)
    {
        if (actId < 0)
        {
            var academicAct = await context.EvaluacionesCompetenciaActa
                .AsNoTracking()
                .Where(item => item.Id == -actId)
                .Select(item => new { item.RutaRelativa, item.TipoContenido, item.NombreOriginal, Code = item.Evaluacion.codigo_inscripcion })
                .SingleOrDefaultAsync(cancellationToken);
            if (academicAct is null || !commissionScope.CanAccessRegistration(academicAct.Code))
            {
                return null;
            }
            var academicPath = PdfStorage.ResolvePath(
                _options.ResultActsDirectory,
                academicAct.RutaRelativa,
                nameof(StageDocumentOptions.ResultActsDirectory));
            return File.Exists(academicPath)
                ? new StageFileDownload(File.OpenRead(academicPath), academicAct.TipoContenido, academicAct.NombreOriginal)
                : null;
        }

        var act = await context.ResultadosEtapaActa
            .AsNoTracking()
            .Where(item => item.Id == actId
                && ManagedStageCodes.Contains(item.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa))
            .Select(item => new { item.RutaRelativa, item.NombreOriginal, item.TipoContenido, Code = item.ResultadoEtapa.CodigoInscripcion })
            .SingleOrDefaultAsync(cancellationToken);
        if (act is null || !commissionScope.CanAccessRegistration(act.Code))
        {
            return null;
        }

        var path = PdfStorage.ResolvePath(
            _options.ResultActsDirectory,
            act.RutaRelativa,
            nameof(StageDocumentOptions.ResultActsDirectory));
        return File.Exists(path)
            ? new StageFileDownload(File.OpenRead(path), act.TipoContenido, act.NombreOriginal)
            : null;
    }

    public async Task<StageFileDownload?> GenerateAsync(
        long stageId,
        Guid userId,
        CancellationToken cancellationToken, bool definitive = false)
    {
        if (!commissionScope.HasGlobalScope) return null;
        var stage = await context.ConvocatoriasEtapa
            .Include(item => item.TipoEtapa)
            .SingleOrDefaultAsync(item => item.Id == stageId, cancellationToken);
        if (stage is null || !HasInstitutionalFormat(stage.CodigoTipoEtapa))
        {
            return null;
        }

        if (definitive && (!SupportsDefinitive(stage.CodigoTipoEtapa)
            || await DefinitiveBlockedReasonAsync(stage, cancellationToken) is not null)) return null;
        var sourceSnapshot = await BuildSnapshotAsync(stage, cancellationToken);
        var snapshot = sourceSnapshot.Where(item => item.Decision != "PENDIENTE").ToList();
        if (stage.CodigoTipoEtapa == StageCodes.FinalResults)
            snapshot = snapshot.OrderBy(item => item.ProfileCode).ThenByDescending(item => item.Score)
                .ThenBy(item => item.RegistrationCode).ToList();
        if (definitive)
            snapshot = snapshot.Where(x => stage.CodigoTipoEtapa == StageCodes.MinimumRequirements
                || x.Decision == StageDecisions.Admitted).OrderBy(x => x.ProfileCode)
                .ThenBy(x => x.RegistrationCode).ToList();
        if (snapshot.Count == 0 && !definitive)
        {
            return null;
        }

        var applicableCount = stage.CodigoTipoEtapa == StageCodes.FinalResults
                ? sourceSnapshot.Count : await GetApplicableCountAsync(stage, cancellationToken);
        var pendingCount = definitive ? 0 : Math.Max(0, applicableCount - snapshot.Count);
        var nextVersion = (await context.ActasConsolidadasEtapa
            .Where(item => item.ConvocatoriaEtapaId == stage.Id)
            .Select(item => (int?)item.Version)
            .MaxAsync(cancellationToken) ?? 0) + 1;

        byte[] pdf;
        string generatedName;
        if (definitive)
        {
            var rows = snapshot.Select((item, index) => new MinimumRequirementsConsolidatedRow(index + 1,
                item.ProfileCode, item.RegistrationCode,
                item.Identification, item.Faculty, item.Program, ResultLabel(item.Decision, stage.CodigoTipoEtapa))).ToArray();
            pdf = DefinitiveResultsActPdfGenerator.Generate(rows, ResolveInstitutionalLogoPath(), stage.CodigoTipoEtapa);
            generatedName = $"acta-definitiva-{stage.CodigoTipoEtapa.ToLowerInvariant()}-{stage.CodigoConvocatoria}-v{nextVersion}.pdf";
        }
        else if (stage.CodigoTipoEtapa == StageCodes.FinalResults)
        {
            pdf = FinalResultsActPdfGenerator.Generate(snapshot.Select((item, index) => new FinalResultsRow(
                index + 1, item.ProfileCode, item.RegistrationCode, item.Identification,
                item.Faculty, item.Program, item.ResumeScore!.Value,
                item.AcademicScore!.Value, item.Score!.Value, item.Decision == "ELEGIBLE")).ToArray(),
                ResolveInstitutionalLogoPath());
            generatedName = $"acta-consolidada-resultados-finales-convocatoria-{stage.CodigoConvocatoria}-v{nextVersion}.pdf";
        }
        else if (stage.CodigoTipoEtapa == StageCodes.PsychologicalTest)
        {
            pdf = PsychologicalConsolidatedActPdfGenerator.Generate(
                snapshot.OrderBy(item => item.ProfileCode).ThenBy(item => item.RegistrationCode)
                    .Select((item, index) => new PsychologicalConsolidatedRow(index + 1,
                        item.ProfileCode, item.RegistrationCode, item.Identification,
                        item.Faculty, item.Program, ResultLabel(item.Decision, stage.CodigoTipoEtapa))).ToArray(),
                ResolveInstitutionalLogoPath());
            generatedName = $"acta-consolidada-prueba-psicologica-convocatoria-{stage.CodigoConvocatoria}-v{nextVersion}.pdf";
        }
        else if (stage.CodigoTipoEtapa == StageCodes.MinimumRequirements)
        {
            pdf = MinimumRequirementsConsolidatedActPdfGenerator.Generate(
                snapshot.Select((item, index) => new MinimumRequirementsConsolidatedRow(
                    index + 1,
                    item.ProfileCode,
                    item.RegistrationCode,
                    item.Identification,
                    item.Faculty,
                    item.Program,
                    ResultLabel(item.Decision, stage.CodigoTipoEtapa))).ToArray(),
                ResolveInstitutionalLogoPath());
            generatedName = $"acta-consolidada-requisitos-minimos-convocatoria-{stage.CodigoConvocatoria}-v{nextVersion}.pdf";
        }
        else
        {
            if (snapshot.Any(item => !item.Score.HasValue))
            {
                return null;
            }

            var orderedRows = snapshot
                .OrderBy(item => item.ProfileCode)
                .ThenBy(item => item.RegistrationCode)
                .Select((item, index) => new WeightedConsolidatedRow(
                    index + 1,
                    item.ProfileCode,
                    item.RegistrationCode,
                    item.Identification,
                    item.Faculty,
                    item.Program,
                    item.Score!.Value,
                    ResultLabel(item.Decision, stage.CodigoTipoEtapa)))
                .ToArray();
            var isAcademic = stage.CodigoTipoEtapa == StageCodes.AcademicCompetencies;
            pdf = WeightedConsolidatedActPdfGenerator.Generate(
                orderedRows,
                isAcademic
                    ? "LISTADO PRELIMINAR PRUEBA DE COMPETENCIAS ACADÉMICAS"
                    : "LISTADO PRELIMINAR ESTUDIO Y VALORACIÓN DE HOJA DE VIDA",
                isAcademic ? 0.40m : 0.60m,
                ResolveInstitutionalLogoPath());
            generatedName = isAcademic
                ? $"acta-consolidada-competencias-academicas-convocatoria-{stage.CodigoConvocatoria}-v{nextVersion}.pdf"
                : $"acta-consolidada-estudio-hoja-vida-convocatoria-{stage.CodigoConvocatoria}-v{nextVersion}.pdf";
        }
        var relativePath = Path.Combine(
            stage.CodigoConvocatoria.ToString(),
            PdfStorage.SafeSegment(stage.CodigoTipoEtapa),
            $"version-{nextVersion}",
            $"{Guid.NewGuid():N}.pdf");
        var absolutePath = PdfStorage.ResolvePath(
            _options.ConsolidatedActsDirectory,
            relativePath,
            nameof(StageDocumentOptions.ConsolidatedActsDirectory));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, pdf, cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var entity = new ActaConsolidadaEtapa
            {
                ConvocatoriaEtapaId = stage.Id,
                EsDefinitiva = definitive,
                Version = nextVersion,
                NombreGenerado = generatedName,
                RutaGenerada = relativePath,
                TamanoGenerado = pdf.LongLength,
                HashGenerado = Hash(pdf),
                HashFuente = ComputeSourceHash(sourceSnapshot, applicableCount, stage.CodigoTipoEtapa),
                CantidadResultados = snapshot.Count,
                CantidadPendientes = pendingCount,
                UsuarioGeneracionId = userId,
                FechaGeneracion = DateTimeOffset.UtcNow,
                Detalles = snapshot.Select((item, index) => new ActaConsolidadaEtapaDetalle
                {
                    ResultadoEtapaId = item.ResultId,
                    Orden = index + 1,
                    CodigoPerfil = item.ProfileCode,
                    CodigoInscripcion = item.RegistrationCode,
                    Identificacion = item.Identification,
                    Facultad = item.Faculty,
                    Programa = item.Program,
                    Resultado = stage.CodigoTipoEtapa == StageCodes.FinalResults
                        ? (item.Decision == "ELEGIBLE" ? StageDecisions.Admitted : StageDecisions.NotAdmitted)
                        : item.Decision,
                    Puntaje = item.Score
                }).ToList()
            };
            context.ActasConsolidadasEtapa.Add(entity);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
            throw;
        }

        return new StageFileDownload(
            new MemoryStream(pdf, writable: false),
            "application/pdf",
            generatedName);
    }

    public async Task<StageOperationResult> UploadSignedAsync(
        long stageId,
        PdfUpload document,
        Guid userId,
        CancellationToken cancellationToken, bool definitive = false)
    {
        if (!commissionScope.HasGlobalScope)
            return StageOperationResult.Failure("La comisión de unidad solo puede consultar resultados y actas individuales.");
        var stage = await context.ConvocatoriasEtapa
            .SingleOrDefaultAsync(item => item.Id == stageId, cancellationToken);
        if (stage is null || !HasInstitutionalFormat(stage.CodigoTipoEtapa))
        {
            return StageOperationResult.Failure("La etapa no tiene habilitado un formato de acta consolidada.");
        }

        if (definitive && (!SupportsDefinitive(stage.CodigoTipoEtapa)
            || await DefinitiveBlockedReasonAsync(stage, cancellationToken) is not null))
            return StageOperationResult.Failure("Las reclamaciones o evaluaciones de la etapa aún no están cerradas.");
        var latest = await context.ActasConsolidadasEtapa
            .Where(item => item.ConvocatoriaEtapaId == stageId && item.EsDefinitiva == definitive)
            .OrderByDescending(item => item.Version)
            .FirstOrDefaultAsync(cancellationToken);
        if (latest is null)
        {
            return StageOperationResult.Failure("Primero debe generar el acta consolidada para firma.");
        }

        var snapshot = await BuildSnapshotAsync(stage, cancellationToken);
        var applicableCount = stage.CodigoTipoEtapa == StageCodes.FinalResults
                ? snapshot.Count : await GetApplicableCountAsync(stage, cancellationToken);
        if (!string.Equals(
                latest.HashFuente,
                ComputeSourceHash(snapshot, applicableCount, stage.CodigoTipoEtapa),
                StringComparison.Ordinal))
        {
            return StageOperationResult.Failure(
                "Los resultados cambiaron después de generar el acta. Genere una nueva versión antes de cargar el documento firmado.");
        }

        var validation = await PdfStorage.ValidateAsync(
            document,
            _options.MaxConsolidatedActSizeBytes,
            cancellationToken);
        if (validation.Pdf is null)
        {
            return StageOperationResult.Failure(validation.Error!);
        }

        var relativePath = Path.Combine(
            stage.CodigoConvocatoria.ToString(),
            PdfStorage.SafeSegment(stage.CodigoTipoEtapa),
            $"version-{latest.Version}",
            $"firmada-{Guid.NewGuid():N}.pdf");
        var absolutePath = PdfStorage.ResolvePath(
            _options.ConsolidatedActsDirectory,
            relativePath,
            nameof(StageDocumentOptions.ConsolidatedActsDirectory));
        var oldPath = string.IsNullOrWhiteSpace(latest.RutaFirmada)
            ? null
            : PdfStorage.ResolvePath(
                _options.ConsolidatedActsDirectory,
                latest.RutaFirmada,
                nameof(StageDocumentOptions.ConsolidatedActsDirectory));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        await File.WriteAllBytesAsync(absolutePath, validation.Pdf.Bytes, cancellationToken);

        try
        {
            latest.NombreFirmado = validation.Pdf.OriginalName;
            latest.RutaFirmada = relativePath;
            latest.TamanoFirmado = validation.Pdf.Bytes.LongLength;
            latest.HashFirmado = validation.Pdf.HashSha256;
            latest.UsuarioCargaFirmadoId = userId;
            latest.FechaCargaFirmado = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            if (oldPath is not null
                && !string.Equals(oldPath, absolutePath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(oldPath))
            {
                File.Delete(oldPath);
            }
            return StageOperationResult.Success(
                $"El acta consolidada firmada quedó asociada a la versión {latest.Version}.");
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

    public async Task<StageFileDownload?> GetSignedAsync(
        long stageId,
        CancellationToken cancellationToken, bool definitive = false)
    {
        if (!commissionScope.HasGlobalScope) return null;
        var act = await context.ActasConsolidadasEtapa
            .AsNoTracking()
            .Where(item => item.ConvocatoriaEtapaId == stageId && item.EsDefinitiva == definitive && item.RutaFirmada != null)
            .OrderByDescending(item => item.Version)
            .Select(item => new { item.RutaFirmada, item.NombreFirmado })
            .FirstOrDefaultAsync(cancellationToken);
        if (act?.RutaFirmada is null)
        {
            return null;
        }

        var path = PdfStorage.ResolvePath(
            _options.ConsolidatedActsDirectory,
            act.RutaFirmada,
            nameof(StageDocumentOptions.ConsolidatedActsDirectory));
        return File.Exists(path)
            ? new StageFileDownload(
                File.OpenRead(path),
                "application/pdf",
                act.NombreFirmado ?? "acta-consolidada-firmada.pdf")
            : null;
    }

    private async Task<List<ResultSnapshot>> BuildSnapshotAsync(
        ConvocatoriaEtapa stage,
        CancellationToken cancellationToken)
    {
        if (stage.CodigoTipoEtapa == StageCodes.FinalResults)
        {
            return await BuildFinalSnapshotAsync(stage.CodigoConvocatoria, cancellationToken);
        }
        var scopedCodes = ScopedRegistrations().Select(registration => registration.codigo);
        var results = await context.ResultadosEtapa
            .AsNoTracking()
            .Include(item => item.Rectificacion)
            .Include(item => item.Acta)
            .Where(item => item.ConvocatoriaEtapaId == stage.Id
                && scopedCodes.Contains(item.CodigoInscripcion))
            .ToListAsync(cancellationToken);
        if (stage.CodigoTipoEtapa == StageCodes.AcademicCompetencies)
        {
            var currentCodes = await context.Evaluacion_Competencia_Consolidado
                .AsNoTracking()
                .Where(item => item.vigente)
                .Select(item => item.codigo_inscripcion)
                .ToListAsync(cancellationToken);
            var currentRegistrationCodes = currentCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            results = results
                .Where(item => currentRegistrationCodes.Contains(item.CodigoInscripcion))
                .ToList();
        }
        var registrations = await ScopedRegistrations()
            .AsNoTracking()
            .Where(item => item.codigo_convocatoria == stage.CodigoConvocatoria)
            .ToDictionaryAsync(item => item.codigo, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var participantIds = registrations.Values.Select(item => item.identificacion_participante).Distinct().ToArray();
        var participants = await context.Participantes
            .AsNoTracking()
            .Where(item => participantIds.Contains(item.identificacion))
            .ToDictionaryAsync(item => item.identificacion, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var profileCodes = registrations.Values.Select(item => item.codigo_perfil).Distinct().ToArray();
        var facultyProfiles = (await context.FacultadPerfil
                .AsNoTracking()
                .Where(item => profileCodes.Contains(item.perfil))
                .Where(item => commissionScope.HasGlobalScope || item.id_comision == commissionScope.CurrentCommissionId)
                .OrderBy(item => item.id)
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.perfil, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var commissionIds = facultyProfiles.Values.Select(item => item.id_comision).Distinct().ToArray();
        var commissions = await context.Comision_Convocatorias
            .AsNoTracking()
            .Where(item => commissionIds.Contains(item.id))
            .Select(item => new { item.id, item.nombre })
            .ToDictionaryAsync(item => item.id, cancellationToken);

        return results.Select(item =>
            {
                if (!registrations.TryGetValue(item.CodigoInscripcion, out var registration)
                    || !participants.TryGetValue(registration.identificacion_participante, out var participant))
                {
                    return null;
                }

                facultyProfiles.TryGetValue(registration.codigo_perfil, out var facultyProfile);
                var commissionId = facultyProfile?.id_comision ?? 0;
                commissions.TryGetValue(commissionId, out var commission);
                var decision = item.Rectificacion?.DecisionNueva ?? item.Decision;
                if (decision is not StageDecisions.Admitted and not StageDecisions.NotAdmitted)
                {
                    return null;
                }

                return new ResultSnapshot(
                    item.Id,
                    item.Acta?.Id,
                    commissionId,
                    commission?.nombre ?? "Sin comisión asignada",
                    facultyProfile?.facultad ?? "No registrada",
                    facultyProfile?.programa ?? "No registrado",
                    registration.codigo_perfil,
                    registration.codigo,
                    $"{participant.nombres} {participant.apellidos}".Trim(),
                    participant.identificacion,
                    decision,
                    item.Rectificacion?.PuntajeNuevo ?? item.Puntaje,
                    item.Acta?.NombreOriginal,
                    item.Acta?.FechaCarga,
                    EnteredByClaim: item.Rectificacion != null
                        && item.Rectificacion.DecisionOriginal == StageDecisions.NotAdmitted
                        && item.Rectificacion.DecisionNueva == StageDecisions.Admitted);
            })
            .Where(item => item is not null)
            .Select(item => item!)
            .OrderBy(item => item.CommissionName)
            .ThenBy(item => item.ProfileCode)
            .ThenBy(item => item.RegistrationCode)
            .ToList();
    }

    public async Task<IReadOnlyDictionary<string, PublicFinalResultDto>> GetFinalResultsAsync(
        int callCode, CancellationToken cancellationToken)
    {
        var rows = await BuildFinalSnapshotAsync(callCode, cancellationToken);
        return rows.Where(row => row.Score.HasValue && row.Decision != "PENDIENTE")
            .ToDictionary(row => row.RegistrationCode, row => new PublicFinalResultDto(
                row.ResumeScore!.Value, row.AcademicScore!.Value,
                FinalResultsCalculation.ResumeWeight * 100, FinalResultsCalculation.AcademicWeight * 100,
                row.ResumeWeightedScore!.Value, row.AcademicWeightedScore!.Value,
                row.Score!.Value, row.Decision));
    }

    private async Task<List<ResultSnapshot>> BuildFinalSnapshotAsync(int callCode, CancellationToken cancellationToken)
    {
        var stages = await context.ConvocatoriasEtapa.AsNoTracking()
            .Where(item => item.CodigoConvocatoria == callCode)
            .ToDictionaryAsync(item => item.CodigoTipoEtapa, cancellationToken);
        async Task<List<ResultSnapshot>> Read(string code) => stages.TryGetValue(code, out var source)
            ? await BuildSnapshotAsync(source, cancellationToken) : [];
        var psychological = await Read(StageCodes.PsychologicalTest);
        var resumes = (await Read(StageCodes.ResumeEvaluation)).ToDictionary(item => item.RegistrationCode);
        var academics = (await Read(StageCodes.AcademicCompetencies)).ToDictionary(item => item.RegistrationCode);
        // Candidates still in the competition, plus registrations with both recorded results.
        // A rejected resume without a competency result has already left the competition.
        var candidates = psychological.Where(item => item.Decision == StageDecisions.Admitted)
            .Concat(resumes.Values).Concat(academics.Values)
            .GroupBy(item => item.RegistrationCode).Select(group => group.Last());
        var rows = new List<ResultSnapshot>();
        foreach (var candidate in candidates)
        {
            resumes.TryGetValue(candidate.RegistrationCode, out var resume);
            academics.TryGetValue(candidate.RegistrationCode, out var academic);
            if (resume?.Decision == StageDecisions.NotAdmitted && academic is null) continue;
            var calculation = FinalResultsCalculation.Calculate(resume?.Score, academic?.Score);
            rows.Add(candidate with
            {
                ResultId = resume?.ResultId ?? candidate.ResultId,
                ActId = null, ActFileName = null, ActUploadedAt = null,
                Decision = calculation.Decision, Score = calculation.Total,
                ResumeScore = resume?.Score, AcademicScore = academic?.Score,
                ResumeWeightedScore = calculation.ResumeContribution,
                AcademicWeightedScore = calculation.AcademicContribution,
                PendingReason = calculation.Total.HasValue ? null
                    : resume?.Score is null ? "Pendiente de hoja de vida"
                    : "Pendiente de competencias consolidadas vigentes",
                SourceDecision = $"{resume?.Decision}|{academic?.Decision}"
            });
        }
        return rows.OrderBy(item => item.CommissionName).ThenBy(item => item.ProfileCode)
            .ThenBy(item => item.RegistrationCode).ToList();
    }

    private async Task<int> GetApplicableCountAsync(
        ConvocatoriaEtapa stage,
        CancellationToken cancellationToken)
    {
        if (stage.CodigoTipoEtapa == StageCodes.MinimumRequirements)
        {
            return await ScopedRegistrations()
                .AsNoTracking()
                .CountAsync(item => item.codigo_convocatoria == stage.CodigoConvocatoria, cancellationToken);
        }

        var previousCode = stage.CodigoTipoEtapa switch
        {
            StageCodes.PsychologicalTest => StageCodes.MinimumRequirements,
            StageCodes.ResumeEvaluation => StageCodes.PsychologicalTest,
            StageCodes.AcademicCompetencies => StageCodes.ResumeEvaluation,
            _ => null
        };
        if (previousCode is null)
        {
            return 0;
        }

        var previousStageId = await context.ConvocatoriasEtapa
            .AsNoTracking()
            .Where(item => item.CodigoConvocatoria == stage.CodigoConvocatoria
                && item.CodigoTipoEtapa == previousCode)
            .Select(item => (long?)item.Id)
            .SingleOrDefaultAsync(cancellationToken);
        var scopedCodes = ScopedRegistrations().Select(registration => registration.codigo);
        return previousStageId is null
            ? 0
            : await context.ResultadosEtapa
                .AsNoTracking()
                .CountAsync(item => item.ConvocatoriaEtapaId == previousStageId
                    && scopedCodes.Contains(item.CodigoInscripcion)
                    && (item.Rectificacion != null
                        ? item.Rectificacion.DecisionNueva
                        : item.Decision) == StageDecisions.Admitted,
                    cancellationToken);
    }

    private string ResolveInstitutionalLogoPath()
    {
        var path = Path.IsPathRooted(_options.InstitutionalLogoPath)
            ? _options.InstitutionalLogoPath
            : Path.Combine(AppContext.BaseDirectory, _options.InstitutionalLogoPath);
        var fullPath = Path.GetFullPath(path);
        return File.Exists(fullPath)
            ? fullPath
            : throw new FileNotFoundException("No se encontró el logo institucional configurado.", fullPath);
    }

    private static IndividualStageActDto MapIndividualAct(ResultSnapshot item) => new(
        item.ResultId,
        item.ActId,
        item.CommissionId,
        item.CommissionName,
        item.Faculty,
        item.Program,
        item.ProfileCode,
        item.RegistrationCode,
        item.ApplicantName,
        item.Identification,
        item.Decision,
        item.Score,
        item.ActId.HasValue,
        item.ActFileName,
        item.ActUploadedAt,
        item.ResumeScore, item.AcademicScore, item.ResumeWeightedScore, item.AcademicWeightedScore, item.PendingReason, EnteredByClaim: item.EnteredByClaim);

    private static string ComputeSourceHash(
        IReadOnlyCollection<ResultSnapshot> items,
        int applicableCount,
        string stageCode)
    {
        if (stageCode == StageCodes.FinalResults)
        {
            return Hash(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
            {
                FormatVersion = 2, ApplicableCount = applicableCount,
                ResumeWeight = FinalResultsCalculation.ResumeWeight,
                AcademicWeight = FinalResultsCalculation.AcademicWeight,
                MinimumScore = FinalResultsCalculation.MinimumScore,
                Results = items.OrderBy(item => item.RegistrationCode, StringComparer.Ordinal).ToArray()
            })));
        }
        if (stageCode is StageCodes.ResumeEvaluation or StageCodes.AcademicCompetencies)
        {
            var factor = stageCode == StageCodes.AcademicCompetencies ? 0.40m : 0.60m;
            var weightedPayload = new
            {
                ApplicableCount = applicableCount,
                WeightingFactor = factor,
                Results = items.Select(item => new
                {
                    item.ResultId,
                    item.ProfileCode,
                    item.RegistrationCode,
                    item.Identification,
                    item.Faculty,
                    item.Program,
                    item.Decision,
                    item.Score, item.EnteredByClaim
                })
            };
            return Hash(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(weightedPayload)));
        }

        var payload = new
        {
            ApplicableCount = applicableCount,
            Results = items.Select(item => new
            {
                item.ResultId,
                item.ProfileCode,
                item.RegistrationCode,
                item.Identification,
                item.Faculty,
                item.Program,
                item.Decision,
                item.Score, item.EnteredByClaim
            })
        };
        return Hash(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));
    }

    private static bool SupportsDefinitive(string code) =>
        code is StageCodes.MinimumRequirements or StageCodes.ResumeEvaluation or StageCodes.AcademicCompetencies;

    public async Task<string?> GetDefinitiveBlockedReasonAsync(long stageId, CancellationToken cancellationToken)
    {
        var stage = await context.ConvocatoriasEtapa.AsNoTracking().Include(x => x.TipoEtapa)
            .SingleOrDefaultAsync(x => x.Id == stageId, cancellationToken);
        if (stage is null || !stage.TipoEtapa.PermiteReclamacion || !SupportsDefinitive(stage.CodigoTipoEtapa))
            return "Esta etapa no tiene publicación posterior a reclamaciones.";
        return await DefinitiveBlockedReasonAsync(stage, cancellationToken);
    }

    private async Task<string?> DefinitiveBlockedReasonAsync(ConvocatoriaEtapa stage, CancellationToken ct)
    {
        if (!stage.ResultadosPublicados && !stage.ResultadosPosterioresPublicados) return "Primero publique los resultados de la etapa.";
        if (stage.FechaFinReclamaciones is null || stage.FechaFinReclamaciones >= DateTimeOffset.UtcNow)
            return "Debe finalizar el período de reclamaciones.";
        var claims = await context.Reclamaciones.AsNoTracking().Include(x => x.Respuesta)
            .Include(x => x.Rectificacion).Where(x => x.ConvocatoriaEtapaId == stage.Id).ToListAsync(ct);
        if (claims.Any(x => x.Respuesta is null || x.SentidoRespuesta == null))
            return "Hay reclamaciones pendientes de respuesta o decisión.";
        if (claims.Any(x => ClaimResponseOutcomes.AllowsCorrection(x.SentidoRespuesta) && x.Rectificacion is null))
            return "Hay reclamaciones que prosperaron pendientes de corregir.";
        var snapshot = await BuildSnapshotAsync(stage, ct);
        var applicable = await GetApplicableCountAsync(stage, ct);
        if (snapshot.Count(x => x.Decision != "PENDIENTE") < applicable)
            return "Hay aspirantes pendientes de evaluación en esta etapa.";
        return null;
    }

    private static bool HasInstitutionalFormat(string stageCode) =>
        stageCode is StageCodes.MinimumRequirements
            or StageCodes.PsychologicalTest
            or StageCodes.ResumeEvaluation
            or StageCodes.AcademicCompetencies
            or StageCodes.FinalResults;

    private static string? FormatAvailabilityMessage(string stageCode) =>
        HasInstitutionalFormat(stageCode) ? null : "La etapa no tiene un formato institucional configurado.";

    private static string Hash(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string ResultLabel(string decision, string stageCode) =>
        stageCode is StageCodes.ResumeEvaluation or StageCodes.AcademicCompetencies or StageCodes.PsychologicalTest
            ? decision == StageDecisions.Admitted ? "APROBADO" : "NO APROBADO"
            : decision == StageDecisions.Admitted ? "ADMITIDO" : "NO ADMITIDO";

    private sealed record ResultSnapshot(
        long ResultId,
        long? ActId,
        int CommissionId,
        string CommissionName,
        string Faculty,
        string Program,
        string ProfileCode,
        string RegistrationCode,
        string ApplicantName,
        string Identification,
        string Decision,
        decimal? Score,
        string? ActFileName,
        DateTimeOffset? ActUploadedAt,
        decimal? ResumeScore = null,
        decimal? AcademicScore = null,
        decimal? ResumeWeightedScore = null,
        decimal? AcademicWeightedScore = null,
        string? PendingReason = null,
        string? SourceDecision = null,
        bool EnteredByClaim = false);
}
