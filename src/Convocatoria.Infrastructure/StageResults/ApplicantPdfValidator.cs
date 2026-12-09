using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf.Advanced;
using System.Text;

namespace Convocatoria.Infrastructure.StageResults;

public static class ApplicantPdfValidator
{
    public static async Task<(byte[]? Bytes, string? Error)> ValidateAsync(Stream input, string name, long length, long maximum, CancellationToken ct)
    {
        if (!string.Equals(Path.GetExtension(name), ".pdf", StringComparison.OrdinalIgnoreCase))
            return (null, "Solo se permiten documentos PDF.");
        if (length <= 0 || length > maximum) return (null, $"El PDF debe pesar máximo {maximum / 1024 / 1024} MB.");
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maximum) return (null, "El archivo supera el tamaño permitido.");
            buffer.Write(chunk, 0, read);
        }
        var bytes = buffer.ToArray();
        if (bytes.Length != length || bytes.Length < 16 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            return (null, "El archivo no contiene un PDF válido.");
        var end = Encoding.ASCII.GetString(bytes.AsSpan(Math.Max(0, bytes.Length - 1024))).TrimEnd('\0',' ','\t','\r','\n');
        if (!end.EndsWith("%%EOF", StringComparison.Ordinal)) return (null, "El PDF está incompleto o tiene contenido adicional no permitido.");
        try
        {
            using var source = new MemoryStream(bytes, false);
            using var doc = PdfReader.Open(source, PdfDocumentOpenMode.Import);
            if (doc.SecuritySettings.IsEncrypted) return (null, "El PDF no debe estar cifrado ni protegido con contraseña.");
            if (doc.PageCount == 0) return (null, "El PDF no contiene páginas.");
            const string forbiddenAction = "El PDF contiene acciones externas o contenido activo no permitido.";
            var links = new HashSet<PdfDictionary>(ReferenceEqualityComparer.Instance);
            var clickActions = new HashSet<PdfDictionary>(ReferenceEqualityComparer.Instance);
            var uriActions = new HashSet<PdfDictionary>(ReferenceEqualityComparer.Instance);
            foreach (var page in doc.Pages)
            {
                if (Resolve(page.Elements["/Annots"]) is not PdfArray annotations) continue;
                foreach (var annotation in annotations.Elements)
                    if (Resolve(annotation) is PdfDictionary link && Name(link, "/Subtype") == "/Link")
                        links.Add(link);
            }

            var pending = new Stack<PdfItem>(doc.Internals.GetAllObjects());
            var seen = new HashSet<PdfItem>(ReferenceEqualityComparer.Instance);
            while (pending.TryPop(out var item))
            {
                ct.ThrowIfCancellationRequested();
                if (!seen.Add(item)) continue;
                if (seen.Count > 200000) return (null, "El PDF es demasiado complejo para validarlo.");
                if (item is PdfReference reference) { pending.Push(reference.Value); continue; }
                if (item is PdfArray array)
                {
                    foreach (var child in array.Elements)
                    {
                        if (Resolve(child) is PdfDictionary target && Name(target, "/S") == "/URI")
                            return (null, forbiddenAction);
                        pending.Push(child);
                    }
                }
                if (item is not PdfDictionary dict) continue;
                foreach (var entry in dict.Elements)
                {
                    if (entry.Key is "/JS" or "/JavaScript" or "/EmbeddedFiles" or "/EF" or "/AF" or "/XFA" or "/RichMediaContent")
                        return (null, "El PDF contiene scripts, archivos adjuntos o contenido activo no permitido.");
                    if (Resolve(entry.Value) is PdfDictionary target)
                    {
                        if (entry.Key is "/OpenAction" or "/AA") return (null, forbiddenAction);
                        if (Name(target, "/S") == "/URI")
                        {
                            if (entry.Key != "/A" || !links.Contains(dict)) return (null, forbiddenAction);
                            clickActions.Add(target);
                        }
                    }
                    if (entry.Value is not null) pending.Push(entry.Value);
                }
                var action = Name(dict, "/S");
                if (action is "/JavaScript" or "/Launch" or "/GoToR" or "/GoToE" or "/SubmitForm" or "/ImportData" or "/Rendition" or "/Movie" or "/Sound")
                    return (null, forbiddenAction);
                if (action == "/URI")
                {
                    if (dict.Elements.ContainsKey("/Next") || !IsAllowedLink(dict.Elements.GetString("/URI")))
                        return (null, forbiddenAction);
                    uriActions.Add(dict);
                }
            }
            if (!uriActions.IsSubsetOf(clickActions)) return (null, forbiddenAction);
            return (bytes, null);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return (null, "No se pudo validar el PDF. Puede estar dañado, cifrado o tener una estructura no admitida. Guárdelo nuevamente como PDF e intente cargarlo.");
        }
    }

    private static PdfItem? Resolve(PdfItem? item) => item is PdfReference reference ? reference.Value : item;

    // In a linearization hint stream, /S is a numeric offset rather than an action name.
    private static string Name(PdfDictionary dictionary, string key) => Resolve(dictionary.Elements[key]) switch
    {
        PdfName name => name.Value,
        PdfNameObject => dictionary.Elements.GetName(key),
        _ => ""
    };

    private static bool IsAllowedLink(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme is "http" or "https" && uri.Host.Length > 0 ||
         uri.Scheme == "mailto" && uri.UserInfo.Length > 0 && uri.Host.Length > 0);

    public static string SafeOriginalName(string name)
    {
        var leaf = name.Replace('\\','/').Split('/').Last();
        return string.Concat(leaf.Select(c => char.IsControl(c) || Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
    }
}
