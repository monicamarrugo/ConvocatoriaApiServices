using System.Security.Cryptography;
using Convocatoria.Application.StageResults;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed record ValidatedPdf(byte[] Bytes, string OriginalName, string HashSha256);

internal static class PdfStorage
{
    public static async Task<(ValidatedPdf? Pdf, string? Error)> ValidateAsync(
        PdfUpload upload,
        long maxSize,
        CancellationToken cancellationToken, bool applicantUpload = false)
    {
        if (!string.Equals(Path.GetExtension(upload.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return (null, "El archivo debe estar en formato PDF.");
        }

        if (upload.Size <= 0 || upload.Size > maxSize)
        {
            return (null, $"El PDF debe pesar máximo {maxSize / 1024 / 1024} MB.");
        }

        if (applicantUpload)
        {
            var check = await ApplicantPdfValidator.ValidateAsync(upload.Content, upload.FileName, upload.Size, maxSize, cancellationToken);
            if (check.Bytes is null) return (null, check.Error);
            return (new ValidatedPdf(check.Bytes, ApplicantPdfValidator.SafeOriginalName(upload.FileName),
                Convert.ToHexString(SHA256.HashData(check.Bytes)).ToLowerInvariant()), null);
        }
        await using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.LongLength != upload.Size || bytes.Length < 5
            || bytes[0] != (byte)'%' || bytes[1] != (byte)'P'
            || bytes[2] != (byte)'D' || bytes[3] != (byte)'F' || bytes[4] != (byte)'-')
        {
            return (null, "El archivo seleccionado no contiene un PDF válido.");
        }

        return (new ValidatedPdf(
            bytes,
            Path.GetFileName(upload.FileName),
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()), null);
    }

    public static string ResolvePath(string rootDirectory, string relativePath, string settingName)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new InvalidOperationException($"No se configuró StageDocuments:{settingName}.");
        }

        var root = Path.GetFullPath(rootDirectory);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        var requiredPrefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(requiredPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta del documento no es válida.");
        }

        return fullPath;
    }

    public static string SafeSegment(string value) =>
        string.Concat(value.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_'));
}
