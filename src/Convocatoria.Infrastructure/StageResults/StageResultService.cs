using System.Security.Cryptography;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed partial class StageResultService(
    ApplicationDbContext context,
    IOptions<StageDocumentOptions> options) : IStageResultService
{
    private readonly StageDocumentOptions _options = options.Value;

    public async Task<MinimumRequirementsEvaluationDto?> GetMinimumRequirementsAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeRegistrationCode(registrationCode);
        var corrected = await CorrectedEvaluation.LoadAsync(context, normalizedCode, StageCodes.MinimumRequirements, cancellationToken);
        if (corrected?.Minimum is not null) return corrected.Minimum;
        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == normalizedCode)
            .Select(item => new { item.codigo, item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);

        if (registration is null)
        {
            return null;
        }

        var stage = await GetStageAsync(registration.codigo_convocatoria, cancellationToken);
        if (stage is null)
        {
            return null;
        }

        var types = await context.Tipo_DocumentoMinimo
            .AsNoTracking()
            .Where(item => item.activo)
            .OrderBy(item => item.orden)
            .ThenBy(item => item.codigo_documento)
            .ToListAsync(cancellationToken);
        var savedRequirements = await context.Inscripcion_DocumentoMinimo
            .AsNoTracking()
            .Where(item => item.codigo_inscripcion == normalizedCode)
            .ToListAsync(cancellationToken);
        var savedByType = savedRequirements
            .GroupBy(item => item.codigo_documento)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.id).First());

        var requirements = types.Select(type =>
        {
            savedByType.TryGetValue(type.codigo_documento, out var saved);
            return new MinimumRequirementItemDto(
                type.codigo_documento,
                type.nombre_documento,
                type.orden,
                GetRequirementOutcome(saved),
                type.permite_no_aplica,
                saved?.observacion);
        }).ToArray();

        var result = await context.ResultadosEtapa
            .AsNoTracking()
            .Include(item => item.Acta)
            .SingleOrDefaultAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == normalizedCode,
                cancellationToken);

        return new MinimumRequirementsEvaluationDto(
            normalizedCode,
            requirements,
            result?.Decision,
            result?.Justificacion,
            result?.Acta is null
                ? null
                : new StageActDto(
                    result.Acta.NombreOriginal,
                    result.Acta.TipoContenido,
                    result.Acta.Tamano,
                    result.Acta.FechaCarga),
            BuildAvailability(stage));
    }

    public async Task<StageOperationResult> SaveMinimumRequirementsAsync(
        SaveMinimumRequirementsCommand command,
        CancellationToken cancellationToken)
    {
        if (await context.RectificacionesResultadoEtapa.AnyAsync(x =>
            x.ResultadoEtapa.CodigoInscripcion == command.RegistrationCode.Trim().ToUpper()
            && x.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.MinimumRequirements, cancellationToken))
            return StageOperationResult.Failure("La evaluación ya tiene una rectificación vigente por reclamación.");

        var normalizedCode = NormalizeRegistrationCode(command.RegistrationCode);

        var justification = command.Justification.Trim();
        if (string.IsNullOrWhiteSpace(justification))
        {
            return StageOperationResult.Failure("La justificación del resultado es obligatoria.");
        }

        var registration = await context.Inscripcion_Convocatorias
            .Where(item => item.codigo == normalizedCode)
            .Select(item => new { item.codigo, item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No se encontró la inscripción indicada.");
        }

        var stage = await GetStageAsync(registration.codigo_convocatoria, cancellationToken);
        if (stage is null)
        {
            return StageOperationResult.Failure("La etapa de requisitos mínimos no está configurada para esta convocatoria.");
        }

        var availability = BuildAvailability(stage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(availability.Message ?? "La etapa no se encuentra habilitada para guardar resultados.");
        }

        var documentTypes = await context.Tipo_DocumentoMinimo
            .AsNoTracking()
            .Where(item => item.activo)
            .Select(item => new
            {
                Code = item.codigo_documento,
                Name = item.nombre_documento,
                AllowsNotApplicable = item.permite_no_aplica
            })
            .ToListAsync(cancellationToken);
        var submittedByType = command.Requirements
            .Where(item => !string.IsNullOrWhiteSpace(item.DocumentCode))
            .GroupBy(item => item.DocumentCode.Trim())
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.OrdinalIgnoreCase);

        if (documentTypes.Count == 0
            || documentTypes.Any(type =>
                !submittedByType.TryGetValue(type.Code, out var item)
                || !MinimumRequirementOutcomes.IsValid(NormalizeOutcome(item.Outcome))))
        {
            return StageOperationResult.Failure(
                "Debe marcar cada requisito mínimo como Cumple, No cumple o No aplica cuando esta opción se encuentre permitida.");
        }

        var invalidNotApplicable = documentTypes.FirstOrDefault(type =>
            NormalizeOutcome(submittedByType[type.Code].Outcome) == MinimumRequirementOutcomes.NotApplicable
            && !type.AllowsNotApplicable);
        if (invalidNotApplicable is not null)
        {
            return StageOperationResult.Failure(
                $"El requisito \"{invalidNotApplicable.Name}\" no permite seleccionar No aplica.");
        }

        // Todos los requisitos deben cumplir o tener una excepción No aplica
        // autorizada en el catálogo. La decisión siempre se deriva en el servidor.
        var normalizedDecision = documentTypes.All(
            type => NormalizeOutcome(submittedByType[type.Code].Outcome)
                is MinimumRequirementOutcomes.Meets or MinimumRequirementOutcomes.NotApplicable)
            ? StageDecisions.Admitted
            : StageDecisions.NotAdmitted;

        var result = await context.ResultadosEtapa
            .SingleOrDefaultAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == normalizedCode,
                cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existingRequirements = await context.Inscripcion_DocumentoMinimo
                .Where(item => item.codigo_inscripcion == normalizedCode)
                .ToListAsync(cancellationToken);

            foreach (var documentType in documentTypes)
            {
                var submitted = submittedByType[documentType.Code];
                var outcome = NormalizeOutcome(submitted.Outcome);
                var entity = existingRequirements
                    .Where(item => item.codigo_documento == documentType.Code)
                    .OrderByDescending(item => item.id)
                    .FirstOrDefault();
                if (entity is null)
                {
                    entity = new ConvocatoriaApiServices.Models.Inscripcion_DocumentoMinimo
                    {
                        codigo_inscripcion = normalizedCode,
                        codigo_documento = documentType.Code
                    };
                    context.Inscripcion_DocumentoMinimo.Add(entity);
                }

                entity.cumple = outcome switch
                {
                    MinimumRequirementOutcomes.Meets => true,
                    MinimumRequirementOutcomes.DoesNotMeet => false,
                    _ => null
                };
                entity.no_aplica = outcome == MinimumRequirementOutcomes.NotApplicable;
                entity.cumplido = outcome == MinimumRequirementOutcomes.Meets;
                entity.no_cumplido = outcome == MinimumRequirementOutcomes.DoesNotMeet;
                entity.observacion = string.IsNullOrWhiteSpace(submitted.Observation)
                    ? null
                    : submitted.Observation.Trim();
            }

            var now = DateTimeOffset.UtcNow;
            if (result is null)
            {
                result = new ResultadoEtapa
                {
                    ConvocatoriaEtapaId = stage.Id,
                    CodigoInscripcion = normalizedCode,
                    FechaResultado = now
                };
                context.ResultadosEtapa.Add(result);
            }

            result.Decision = normalizedDecision;
            result.Justificacion = justification;
            result.UsuarioEvaluadorId = command.EvaluatorUserId;
            result.FechaActualizacion = now;

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var decisionLabel = normalizedDecision == StageDecisions.Admitted
                ? "ADMITIDO"
                : "NO ADMITIDO";
            return StageOperationResult.Success(
                $"La evaluación de requisitos mínimos fue guardada correctamente con resultado automático {decisionLabel}.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<StageOperationResult> UploadMinimumRequirementsActAsync(
        UploadMinimumRequirementsActCommand command,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeRegistrationCode(command.RegistrationCode);
        var registration = await context.Inscripcion_Convocatorias
            .AsNoTracking()
            .Where(item => item.codigo == normalizedCode)
            .Select(item => new { item.codigo_convocatoria })
            .SingleOrDefaultAsync(cancellationToken);
        if (registration is null)
        {
            return StageOperationResult.Failure("No se encontró la inscripción indicada.");
        }

        var stage = await GetStageAsync(registration.codigo_convocatoria, cancellationToken);
        if (stage is null)
        {
            return StageOperationResult.Failure("La etapa de requisitos mínimos no está configurada para esta convocatoria.");
        }

        var availability = BuildAvailability(stage);
        if (!availability.CanWrite)
        {
            return StageOperationResult.Failure(availability.Message ?? "La etapa no se encuentra habilitada para cargar el acta.");
        }

        var result = await context.ResultadosEtapa
            .Include(item => item.Acta)
            .SingleOrDefaultAsync(item =>
                item.ConvocatoriaEtapaId == stage.Id && item.CodigoInscripcion == normalizedCode,
                cancellationToken);
        if (result?.Decision is null)
        {
            return StageOperationResult.Failure("Primero debe guardar la evaluación de requisitos mínimos.");
        }

        var actValidation = await ReadAndValidateActAsync(command.Act, cancellationToken);
        if (!actValidation.Succeeded)
        {
            return StageOperationResult.Failure(actValidation.Error!);
        }

        var storedName = $"{Guid.NewGuid():N}.pdf";
        var relativePath = Path.Combine(
            registration.codigo_convocatoria.ToString(),
            StageCodes.MinimumRequirements,
            SafePathSegment(normalizedCode),
            storedName);
        var absolutePath = ResolveActPath(relativePath);
        var oldAbsolutePath = result.Acta is null ? null : ResolveActPath(result.Acta.RutaRelativa);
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
            result.Acta.HashSha256 = Convert.ToHexString(SHA256.HashData(actValidation.Bytes)).ToLowerInvariant();
            result.Acta.UsuarioCargaId = command.UploaderUserId;
            result.Acta.FechaCarga = now;

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            if (oldAbsolutePath is not null
                && !string.Equals(oldAbsolutePath, absolutePath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(oldAbsolutePath))
            {
                File.Delete(oldAbsolutePath);
            }

            return StageOperationResult.Success("El acta firmada fue cargada correctamente.");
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
    }

    public async Task<StageFileDownload?> GenerateMinimumRequirementsActDraftAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeRegistrationCode(registrationCode);
        var header = await (
            from registration in context.Inscripcion_Convocatorias.AsNoTracking()
            join participant in context.Participantes.AsNoTracking()
                on registration.identificacion_participante equals participant.identificacion
            join profile in context.Perfiles.AsNoTracking()
                on registration.codigo_perfil equals profile.codigo
            where registration.codigo == normalizedCode
            select new
            {
                RegistrationCode = registration.codigo,
                RegistrationProfile = registration.codigo_perfil,
                ProfileName = profile.nombre,
                IdentificationType = participant.tipo_identificacion,
                participant.identificacion,
                participant.nombres,
                participant.apellidos
            }).SingleOrDefaultAsync(cancellationToken);
        if (header is null)
        {
            return null;
        }

        var stageResult = await context.ResultadosEtapa
            .AsNoTracking()
            .Where(item =>
                item.CodigoInscripcion == normalizedCode
                && item.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.MinimumRequirements)
            .Select(item => new
            {
                item.Decision,
                item.Justificacion,
                item.FechaActualizacion
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (stageResult is null || string.IsNullOrWhiteSpace(stageResult.Decision))
        {
            return null;
        }

        var savedActRequirements = await (
            from saved in context.Inscripcion_DocumentoMinimo.AsNoTracking()
            join type in context.Tipo_DocumentoMinimo.AsNoTracking()
                on saved.codigo_documento equals type.codigo_documento
            where saved.codigo_inscripcion == normalizedCode
                && type.activo
            orderby type.orden, type.codigo_documento
            select new
            {
                DocumentName = type.nombre_documento,
                saved.cumple,
                saved.cumplido,
                saved.no_cumplido,
                saved.no_aplica,
                saved.observacion
            })
            .ToListAsync(cancellationToken);
        var requirements = savedActRequirements.Select(item => new MinimumRequirementsActRequirement(
            item.DocumentName,
            GetRequirementOutcome(item.cumple, item.cumplido, item.no_cumplido, item.no_aplica),
            item.observacion)).ToArray();

        var facultyProfile = await context.FacultadPerfil
            .AsNoTracking()
            .Where(item => item.perfil == header.RegistrationProfile)
            .OrderBy(item => item.id)
            .Select(item => new { item.facultad, item.programa })
            .FirstOrDefaultAsync(cancellationToken);

        var corrected = (await CorrectedEvaluation.LoadAsync(context, normalizedCode, StageCodes.MinimumRequirements, cancellationToken))?.Minimum;
        if (corrected is not null)
            requirements = corrected.Requirements.Select(x => new MinimumRequirementsActRequirement(
                x.DocumentName, x.Outcome, x.Observation)).ToArray();
        var pdf = MinimumRequirementsActPdfGenerator.Generate(new MinimumRequirementsActData(
            facultyProfile?.facultad ?? "No registrada",
            facultyProfile?.programa ?? header.ProfileName,
            header.RegistrationProfile,
            $"{header.IdentificationType} {header.identificacion}".Trim(),
            $"{header.nombres} {header.apellidos}".Trim(),
            header.RegistrationCode,
            requirements,
            corrected?.Decision ?? stageResult.Decision,
            ResolveInstitutionalLogoPath()));

        return new StageFileDownload(
            new MemoryStream(pdf, writable: false),
            "application/pdf",
            $"acta-requisitos-minimos-{SafePathSegment(normalizedCode)}.pdf");
    }

    public async Task<StageFileDownload?> GetMinimumRequirementsActAsync(
        string registrationCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = NormalizeRegistrationCode(registrationCode);
        var act = await context.ResultadosEtapaActa
            .AsNoTracking()
            .Where(item =>
                item.ResultadoEtapa.CodigoInscripcion == normalizedCode
                && item.ResultadoEtapa.ConvocatoriaEtapa.CodigoTipoEtapa == StageCodes.MinimumRequirements)
            .Select(item => new { item.RutaRelativa, item.NombreOriginal, item.TipoContenido })
            .SingleOrDefaultAsync(cancellationToken);
        if (act is null)
        {
            return null;
        }

        var fullPath = ResolveActPath(act.RutaRelativa);
        return File.Exists(fullPath)
            ? new StageFileDownload(File.OpenRead(fullPath), act.TipoContenido, act.NombreOriginal)
            : null;
    }

    private Task<ConvocatoriaEtapa?> GetStageAsync(int convocatoriaCode, CancellationToken cancellationToken) =>
        context.ConvocatoriasEtapa
            .Include(item => item.TipoEtapa)
            .SingleOrDefaultAsync(item =>
                item.CodigoConvocatoria == convocatoriaCode
                && item.CodigoTipoEtapa == StageCodes.MinimumRequirements,
                cancellationToken);

    private static StageAvailabilityDto BuildAvailability(ConvocatoriaEtapa stage)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var canWrite = stage.Activa && stage.FechaInicio <= today && today <= stage.FechaFin;
        var message = canWrite
            ? null
            : !stage.Activa
                ? "La etapa de requisitos mínimos está inactiva. Puede consultar el resultado, pero no modificarlo."
                : $"La etapa permite guardar resultados entre {stage.FechaInicio:dd/MM/yyyy} y {stage.FechaFin:dd/MM/yyyy}.";
        return new StageAvailabilityDto(canWrite, stage.FechaInicio, stage.FechaFin, message);
    }

    private async Task<(bool Succeeded, byte[]? Bytes, string? Error)> ReadAndValidateActAsync(
        StageActUpload act,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(Path.GetExtension(act.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return (false, null, "El acta debe ser un archivo PDF.");
        }

        if (act.Size <= 0 || act.Size > _options.MaxActSizeBytes)
        {
            return (false, null, $"El acta debe pesar máximo {_options.MaxActSizeBytes / 1024 / 1024} MB.");
        }

        await using var buffer = new MemoryStream();
        await act.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.LongLength != act.Size || bytes.Length < 5
            || bytes[0] != (byte)'%' || bytes[1] != (byte)'P' || bytes[2] != (byte)'D'
            || bytes[3] != (byte)'F' || bytes[4] != (byte)'-')
        {
            return (false, null, "El archivo seleccionado no contiene un PDF válido.");
        }

        return (true, bytes, null);
    }

    private string ResolveActPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(_options.ResultActsDirectory))
        {
            throw new InvalidOperationException("No se configuró StageDocuments:ResultActsDirectory.");
        }

        var root = Path.GetFullPath(_options.ResultActsDirectory);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta del acta no es válida.");
        }

        return fullPath;
    }

    private static string NormalizeRegistrationCode(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    internal static string? GetRequirementOutcome(
        ConvocatoriaApiServices.Models.Inscripcion_DocumentoMinimo? item) =>
        item is null
            ? null
            : GetRequirementOutcome(item.cumple, item.cumplido, item.no_cumplido, item.no_aplica);

    private static string? GetRequirementOutcome(
        bool? meets,
        bool legacyMeets,
        bool legacyDoesNotMeet,
        bool notApplicable) =>
        notApplicable
            ? MinimumRequirementOutcomes.NotApplicable
            : meets switch
            {
                true => MinimumRequirementOutcomes.Meets,
                false => MinimumRequirementOutcomes.DoesNotMeet,
                null when legacyMeets => MinimumRequirementOutcomes.Meets,
                null when legacyDoesNotMeet => MinimumRequirementOutcomes.DoesNotMeet,
                _ => null
            };

    private static string? NormalizeOutcome(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private string ResolveInstitutionalLogoPath()
    {
        if (string.IsNullOrWhiteSpace(_options.InstitutionalLogoPath))
        {
            throw new InvalidOperationException("No se configuró StageDocuments:InstitutionalLogoPath.");
        }

        var path = Path.IsPathRooted(_options.InstitutionalLogoPath)
            ? _options.InstitutionalLogoPath
            : Path.Combine(AppContext.BaseDirectory, _options.InstitutionalLogoPath);
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("No se encontró el logo institucional configurado.", fullPath);
        }

        return fullPath;
    }

    private static string SafePathSegment(string value) =>
        string.Concat(value.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_'));

}
