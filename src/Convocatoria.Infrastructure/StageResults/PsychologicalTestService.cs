using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed class PsychologicalTestService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options) : IPsychologicalTestService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<PsychologicalTestDashboardDto?> GetDashboardAsync(
        int callCode,
        string? profileCode,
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
                && (item.CodigoTipoEtapa == StageCodes.MinimumRequirements
                    || item.CodigoTipoEtapa == StageCodes.PsychologicalTest))
            .ToListAsync(cancellationToken);
        var minimumStageId = stages
            .Where(item => item.CodigoTipoEtapa == StageCodes.MinimumRequirements)
            .Select(item => item.Id)
            .SingleOrDefault();
        var psychologicalStage = stages.SingleOrDefault(
            item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest);
        if (psychologicalStage is null)
        {
            return null;
        }

        var admittedCodes = minimumStageId == 0
            ? Array.Empty<string>()
            : await context.ResultadosEtapa
                .AsNoTracking()
                .Where(item =>
                    item.ConvocatoriaEtapaId == minimumStageId
                    && (item.Rectificacion != null
                        ? item.Rectificacion.DecisionNueva
                        : item.Decision) == StageDecisions.Admitted)
                .Select(item => item.CodigoInscripcion)
                .ToArrayAsync(cancellationToken);

        var candidates = await (
            from registration in context.Inscripcion_Convocatorias.AsNoTracking()
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            join profile in context.Perfiles.AsNoTracking()
                on registration.codigo_perfil equals profile.codigo
            where registration.codigo_convocatoria == callCode
                && admittedCodes.Contains(registration.codigo)
            orderby profile.codigo, participant.apellidos, participant.nombres
            select new PsychologicalApplicantDto(
                registration.codigo,
                participant.identificacion,
                participant.nombres,
                participant.apellidos,
                profile.codigo,
                profile.nombre,
                null, null))
            .ToListAsync(cancellationToken);

        var candidateCodes = candidates.Select(item => item.RegistrationCode).ToArray();
        var results = candidateCodes.Length == 0
            ? new Dictionary<string, string?>()
            : await context.ResultadosEtapa
                .AsNoTracking()
                .Where(item =>
                    item.ConvocatoriaEtapaId == psychologicalStage.Id
                    && candidateCodes.Contains(item.CodigoInscripcion))
                .ToDictionaryAsync(
                    item => item.CodigoInscripcion,
                    item => item.Rectificacion != null
                        ? item.Rectificacion.DecisionNueva
                        : item.Decision,
                    cancellationToken);

        var reports = await context.Set<InformePsicologico>().AsNoTracking()
            .Where(item => candidateCodes.Contains(item.CodigoInscripcion))
            .ToDictionaryAsync(item => item.CodigoInscripcion, cancellationToken);
        candidates = candidates
            .Select(item => item with
            {
                Decision = results.GetValueOrDefault(item.RegistrationCode),
                Report = reports.TryGetValue(item.RegistrationCode, out var report)
                    ? new StageActDto(report.NombreOriginal, "application/pdf", report.Tamano, report.FechaCarga) : null
            })
            .ToList();

        var profiles = candidates
            .GroupBy(item => item.ProfileCode)
            .Select(group => new PsychologicalProfileDto(
                group.Key,
                group.First().ProfileName))
            .OrderBy(item => item.Code)
            .ToArray();

        var normalizedProfile = string.IsNullOrWhiteSpace(profileCode)
            ? null
            : profileCode.Trim();
        var filteredCandidates = normalizedProfile is null
            ? candidates
            : candidates
                .Where(item => item.ProfileCode == normalizedProfile)
                .ToList();

        return new PsychologicalTestDashboardDto(
            call.codigo,
            call.nombre,
            normalizedProfile,
            BuildAvailability(psychologicalStage),
            profiles,
            filteredCandidates);
    }

    public async Task<StageOperationResult> SaveResultsAsync(
        SavePsychologicalResultsCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Results.Count == 0)
        {
            return StageOperationResult.Failure("No se enviaron resultados para guardar.");
        }

        var submitted = command.Results
            .Where(item => !string.IsNullOrWhiteSpace(item.RegistrationCode))
            .GroupBy(item => item.RegistrationCode.Trim().ToUpperInvariant())
            .ToDictionary(group => group.Key, group => group.Last().Decision.Trim().ToUpperInvariant());
        if (submitted.Count == 0
            || submitted.Values.Any(decision =>
                decision is not StageDecisions.Admitted and not StageDecisions.NotAdmitted))
        {
            return StageOperationResult.Failure(
                "Cada resultado debe indicar ADMITIDO o NO_ADMITIDO.");
        }

        var stages = await context.ConvocatoriasEtapa
            .Where(item =>
                item.CodigoConvocatoria == command.CallCode
                && (item.CodigoTipoEtapa == StageCodes.MinimumRequirements
                    || item.CodigoTipoEtapa == StageCodes.PsychologicalTest))
            .ToListAsync(cancellationToken);
        var minimumStageId = stages
            .Where(item => item.CodigoTipoEtapa == StageCodes.MinimumRequirements)
            .Select(item => item.Id)
            .SingleOrDefault();
        var psychologicalStage = stages.SingleOrDefault(
            item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest);
        if (psychologicalStage is null || minimumStageId == 0)
        {
            return StageOperationResult.Failure(
                "Las etapas de requisitos mínimos y prueba psicológica deben estar configuradas.");
        }

        var availability = BuildAvailability(psychologicalStage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(
                availability.Message ?? "La etapa no está habilitada para guardar resultados.");
        }

        var codes = submitted.Keys.ToArray();
        var registrations = await context.Inscripcion_Convocatorias
            .Where(item =>
                item.codigo_convocatoria == command.CallCode
                && codes.Contains(item.codigo))
            .ToListAsync(cancellationToken);
        var eligibleCodes = await context.ResultadosEtapa
            .AsNoTracking()
            .Where(item =>
                item.ConvocatoriaEtapaId == minimumStageId
                && (item.Rectificacion != null
                    ? item.Rectificacion.DecisionNueva
                    : item.Decision) == StageDecisions.Admitted
                && codes.Contains(item.CodigoInscripcion))
            .Select(item => item.CodigoInscripcion)
            .ToArrayAsync(cancellationToken);
        if (registrations.Count != codes.Length || eligibleCodes.Length != codes.Length)
        {
            return StageOperationResult.Failure(
                "Uno o más aspirantes no pertenecen a la convocatoria o no fueron admitidos en requisitos mínimos.");
        }

        var existing = await context.ResultadosEtapa
            .Where(item =>
                item.ConvocatoriaEtapaId == psychologicalStage.Id
                && codes.Contains(item.CodigoInscripcion))
            .ToDictionaryAsync(item => item.CodigoInscripcion, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var registration in registrations)
        {
            var decision = submitted[registration.codigo];
            if (!existing.TryGetValue(registration.codigo, out var result))
            {
                result = new ResultadoEtapa
                {
                    ConvocatoriaEtapaId = psychologicalStage.Id,
                    CodigoInscripcion = registration.codigo,
                    FechaResultado = now
                };
                context.ResultadosEtapa.Add(result);
            }

            result.Decision = decision;
            result.Puntaje = null;
            result.Justificacion = string.Empty;
            result.UsuarioEvaluadorId = command.EvaluatorUserId;
            result.FechaActualizacion = now;

            // Se mantiene sincronizado temporalmente para consultas heredadas.
            registration.admitido_psicologica = decision == StageDecisions.Admitted;
        }

        await context.SaveChangesAsync(cancellationToken);
        return StageOperationResult.Success(
            $"Se guardaron {submitted.Count} resultado(s) de la prueba psicológica.");
    }

    public async Task<StageFileDownload?> GenerateReportAsync(
        int callCode,
        string? profileCode,
        CancellationToken cancellationToken)
    {
        var dashboard = await GetDashboardAsync(callCode, profileCode, cancellationToken);
        if (dashboard is null || dashboard.Applicants.Count == 0)
        {
            return null;
        }

        var profileCodes = dashboard.Applicants
            .Select(item => item.ProfileCode)
            .Distinct()
            .ToArray();
        var profileLocations = await context.FacultadPerfil
            .AsNoTracking()
            .Where(item => profileCodes.Contains(item.perfil))
            .OrderBy(item => item.id)
            .ToListAsync(cancellationToken);
        var locationByProfile = profileLocations
            .GroupBy(item => item.perfil)
            .ToDictionary(group => group.Key, group => group.First());

        var rows = dashboard.Applicants.Select(item =>
        {
            locationByProfile.TryGetValue(item.ProfileCode, out var location);
            return new PsychologicalTestReportRow(
                item.RegistrationCode,
                item.Identification,
                $"{item.FirstNames} {item.LastNames}".Trim(),
                location?.facultad ?? string.Empty,
                location?.programa ?? string.Empty,
                item.ProfileCode,
                item.Decision ?? string.Empty);
        }).ToArray();
        var scope = string.IsNullOrWhiteSpace(profileCode)
            ? "Todos los perfiles"
            : $"Perfil {profileCode.Trim()}";
        var bytes = PsychologicalTestReportPdfGenerator.Generate(
            new PsychologicalTestReportData(
                dashboard.CallName,
                scope,
                DateTime.Now,
                rows,
                ResolveInstitutionalLogoPath()));
        var suffix = string.IsNullOrWhiteSpace(profileCode)
            ? "todos-los-perfiles"
            : SafeFileSegment(profileCode);
        return new StageFileDownload(
            new MemoryStream(bytes, writable: false),
            "application/pdf",
            $"resultados-psicologia-{callCode}-{suffix}.pdf");
    }

    public async Task<StageOperationResult> UploadIndividualReportAsync(
        string registrationCode, PdfUpload report, Guid userId, CancellationToken cancellationToken)
    {
        var code = registrationCode.Trim().ToUpperInvariant();
        var callCode = await context.Inscripcion_Convocatorias.AsNoTracking().Where(item => item.codigo == code)
            .Select(item => (int?)item.codigo_convocatoria).SingleOrDefaultAsync(cancellationToken);
        if (callCode is null) return StageOperationResult.Failure("No se encontró la inscripción.");
        var stages = await context.ConvocatoriasEtapa.AsNoTracking().Where(item => item.CodigoConvocatoria == callCode
            && (item.CodigoTipoEtapa == StageCodes.PsychologicalTest || item.CodigoTipoEtapa == StageCodes.MinimumRequirements))
            .ToListAsync(cancellationToken);
        var stage = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.PsychologicalTest);
        var minimum = stages.SingleOrDefault(item => item.CodigoTipoEtapa == StageCodes.MinimumRequirements);
        if (stage is null || minimum is null) return StageOperationResult.Failure("Las etapas de evaluación no están configuradas.");
        var availability = BuildAvailability(stage);
        if (!availability.CanWrite) return StageOperationResult.Failure(availability.Message!);
        var eligible = await context.ResultadosEtapa.AsNoTracking().AnyAsync(item => item.ConvocatoriaEtapaId == minimum.Id
            && item.CodigoInscripcion == code && (item.Rectificacion != null ? item.Rectificacion.DecisionNueva : item.Decision) == StageDecisions.Admitted, cancellationToken);
        if (!eligible) return StageOperationResult.Failure("El aspirante no está admitido en requisitos mínimos.");
        var validation = await PdfStorage.ValidateAsync(report, Math.Min(_options.MaxActSizeBytes, 10 * 1024 * 1024), cancellationToken);
        if (validation.Pdf is null) return StageOperationResult.Failure(validation.Error!);
        var pdf = validation.Pdf;
        if (pdf.OriginalName.Length > 255) return StageOperationResult.Failure("El nombre del archivo es demasiado largo.");
        var entity = await context.Set<InformePsicologico>().SingleOrDefaultAsync(item => item.CodigoInscripcion == code, cancellationToken);
        var previousPath = entity is null ? null : PdfStorage.ResolvePath(_options.ResultActsDirectory, entity.RutaRelativa, nameof(StageDocumentOptions.ResultActsDirectory));
        var relativePath = Path.Combine(callCode.Value.ToString(), "INFORMES_PSICOLOGICOS", PdfStorage.SafeSegment(code), $"{Guid.NewGuid():N}.pdf");
        var path = PdfStorage.ResolvePath(_options.ResultActsDirectory, relativePath, nameof(StageDocumentOptions.ResultActsDirectory));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            await File.WriteAllBytesAsync(path, pdf.Bytes, cancellationToken);
            if (entity is null) { entity = new InformePsicologico { CodigoInscripcion = code }; context.Add(entity); }
            entity.NombreOriginal = pdf.OriginalName; entity.RutaRelativa = relativePath; entity.Tamano = pdf.Bytes.LongLength;
            entity.HashSha256 = pdf.HashSha256; entity.UsuarioCargaId = userId; entity.FechaCarga = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (File.Exists(path)) File.Delete(path);
            throw;
        }
        if (previousPath is not null && File.Exists(previousPath)) File.Delete(previousPath);
        return StageOperationResult.Success("El informe psicológico fue cargado correctamente.");
    }

    public async Task<StageFileDownload?> GetIndividualReportAsync(string registrationCode, CancellationToken cancellationToken)
    {
        var code = registrationCode.Trim().ToUpperInvariant();
        var report = await context.Set<InformePsicologico>().AsNoTracking()
            .SingleOrDefaultAsync(item => item.CodigoInscripcion == code, cancellationToken);
        if (report is null) return null;
        var path = PdfStorage.ResolvePath(_options.ResultActsDirectory, report.RutaRelativa, nameof(StageDocumentOptions.ResultActsDirectory));
        return File.Exists(path) ? new StageFileDownload(File.OpenRead(path), "application/pdf", report.NombreOriginal) : null;
    }

    private static StageAvailabilityDto BuildAvailability(ConvocatoriaEtapa stage)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (!stage.Activa)
        {
            return new StageAvailabilityDto(
                false,
                stage.FechaInicio,
                stage.FechaFin,
                "La etapa de prueba psicológica está deshabilitada.");
        }

        if (today < stage.FechaInicio)
        {
            return new StageAvailabilityDto(
                false,
                stage.FechaInicio,
                stage.FechaFin,
                $"La etapa estará habilitada desde el {stage.FechaInicio:dd/MM/yyyy}.");
        }

        if (today > stage.FechaFin)
        {
            return new StageAvailabilityDto(
                false,
                stage.FechaInicio,
                stage.FechaFin,
                $"La etapa finalizó el {stage.FechaFin:dd/MM/yyyy}.");
        }

        return new StageAvailabilityDto(
            true,
            stage.FechaInicio,
            stage.FechaFin,
            null);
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

    private static string SafeFileSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value
            .Trim()
            .ToLowerInvariant()
            .Select(character => invalid.Contains(character) ? '-' : character)
            .ToArray());
    }
}
