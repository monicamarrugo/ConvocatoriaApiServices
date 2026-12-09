using System.Net;
using Convocatoria.Application.Abstractions;

namespace Convocatoria.Infrastructure.Email;

internal sealed class ApplicantNotificationService(IEmailSender emailSender) : IApplicantNotificationService
{
    public Task RegistrationCreatedAsync(string email, string fullName, string registrationCode, string callName, int callYear, CancellationToken cancellationToken = default)
    {
        var name = WebUtility.HtmlEncode(fullName);
        var code = WebUtility.HtmlEncode(registrationCode);
        var call = BuildCallLabel(callName, callYear);
        var callHtml = WebUtility.HtmlEncode(call);
        var subject = $"Código de registro {registrationCode} - {call}";
        var html = $"<p>Hola {name},</p><p>El proceso de registro en el Concurso Público de Méritos para la vinculación de docentes de planta a la Universidad de Cartagena, en el marco de la <strong>{callHtml}</strong>, se ha completado de manera exitosa. El sistema le ha asignado un Código Único de Identificación, el cual debe guardar en un lugar seguro, ya que es confidencial, intransferible y obligatorio para todas las etapas del concurso.</p>" +
            $"<p>Su código único de registro es: <strong>{code}</strong>.</p><p>Este registro no constituye inscripción. Por tanto, lo invitamos a continuar el proceso de inscripción, realizando el cargue de la documentación correspondiente.</p>{BuildHtmlSignature()}";
        var text = $"Hola {fullName}. Su registro en el marco de la {call} fue realizado correctamente. Su código único de registro es: {registrationCode}. Conserve este código.{BuildTextSignature()}";
        return emailSender.SendAsync(new EmailMessage(registrationCode, "REGISTRO_INSCRIPCION", email, subject, html, text), cancellationToken);
    }

    public Task DocumentUploadSessionClosedAsync(
        string email,
        string fullName,
        string registrationCode,
        string callName,
        int callYear,
        IReadOnlyCollection<string> sessionDocumentTypes,
        IReadOnlyCollection<string> allUploadedDocumentTypes,
        CancellationToken cancellationToken = default)
    {
        var name = WebUtility.HtmlEncode(fullName);
        var code = WebUtility.HtmlEncode(registrationCode);
        var call = BuildCallLabel(callName, callYear);
        var callHtml = WebUtility.HtmlEncode(call);
        var sessionHtmlList = BuildHtmlList(sessionDocumentTypes);
        var sessionTextList = BuildTextList(sessionDocumentTypes);
        var allDocumentsHtml = allUploadedDocumentTypes.Count > 0
            ? $"<ul>{BuildHtmlList(allUploadedDocumentTypes)}</ul>"
            : "<p>No hay documentos cargados actualmente.</p>";
        var allDocumentsText = allUploadedDocumentTypes.Count > 0
            ? BuildTextList(allUploadedDocumentTypes)
            : "- No hay documentos cargados actualmente.";
        var subject = $"Resumen de carga de documentos - {registrationCode} - {call}";
        var html = $"""
            <p>Hola {name},</p>
            <p>Finalizaste una sesión de carga para el registro <strong>{code}</strong>, en el marco de la <strong>{callHtml}</strong>.</p>
            <p><strong>Documentos cargados o actualizados durante esta sesión:</strong></p>
            <ul>{sessionHtmlList}</ul>
            <p><strong>Resumen de todos los documentos cargados hasta el momento:</strong></p>
            {allDocumentsHtml}
            <p>Podrá ingresar nuevamente con su código durante el periodo de inscripción establecido en la convocatoria.</p>
            {BuildHtmlSignature()}
            """;
        var text = $"""
            Hola {fullName}.

            Finalizaste una sesión de carga para el registro {registrationCode}, en el marco de la {call}.

            Documentos cargados o actualizados durante esta sesión:
            {sessionTextList}

            Resumen de todos los documentos cargados hasta el momento:
            {allDocumentsText}

            Podrá ingresar nuevamente con su código mientras la etapa permanezca abierta.
            {BuildTextSignature()}
            """;

        return emailSender.SendAsync(new EmailMessage(registrationCode, "CIERRE_SESION_DOCUMENTOS", email, subject, html, text), cancellationToken);
    }

    public Task RegistrationFinalizedAsync(
        string email,
        string fullName,
        string registrationCode,
        string callName,
        int callYear,
        IReadOnlyCollection<string> uploadedDocumentTypes,
        CancellationToken cancellationToken = default)
    {
        var name = WebUtility.HtmlEncode(fullName);
        var code = WebUtility.HtmlEncode(registrationCode);
        var call = BuildCallLabel(callName, callYear);
        var callHtml = WebUtility.HtmlEncode(call);
        var htmlList = BuildHtmlList(uploadedDocumentTypes);
        var textList = BuildTextList(uploadedDocumentTypes);
        var subject = $"Inscripción finalizada - {registrationCode} - {call}";
        var html = $"""
            <p>Hola {name},</p>
            <p>Ha completado exitosamente su inscripción en el Concurso Público de Méritos para la
            vinculación de docentes de planta a la Universidad de Cartagena, en el marco de la
            <strong>{callHtml}</strong>. El sistema ha recibido
            los siguientes archivos digitales:.</p>
            <ul>{htmlList}</ul>
            <p>Esta constancia confirma su inscripción, pero no implica la aprobación de la etapa de
            verificación de requisitos mínimos.</p>
            <p>La etapa de inscripción será el único momento dentro de la convocatoria habilitado para anexar
            documentación por parte del aspirante. En las etapas posteriores el aspirante no podrá adicionar,
            modificar o eliminar documentos.</p>
            {BuildHtmlSignature()}
            """;
        var text = $"""
            Hola {fullName}.

            Tu inscripción con código de registro {registrationCode}, en el marco de la {call}, fue finalizada correctamente.

            Documentos cargados al momento de la finalización:
            {textList}

            La etapa de inscripción constituirá la única oportunidad dentro de la convocatoria en la cual el aspirante podrá 
            aportar la documentación requerida o que pretenda hacer valer en el proceso. Una vez finalizada dicha etapa, 
            el aspirante no podrá adicionar, sustituir, modificar o eliminar documentos en las etapas subsiguientes.

            {BuildTextSignature()}
            """;

        return emailSender.SendAsync(new EmailMessage(registrationCode, "FINALIZACION_INSCRIPCION", email, subject, html, text), cancellationToken);
    }

    private static string BuildHtmlList(IEnumerable<string> documents) =>
        string.Join(string.Empty, documents.Select(document => $"<li>{WebUtility.HtmlEncode(document)}</li>"));

    private static string BuildTextList(IEnumerable<string> documents) =>
        string.Join(Environment.NewLine, documents.Select(document => $"- {document}"));

    private static string BuildCallLabel(string callName, int callYear)
    {
        var normalizedName = string.IsNullOrWhiteSpace(callName) ? "Convocatoria" : callName.Trim();
        if (!normalizedName.StartsWith("Convocatoria", StringComparison.OrdinalIgnoreCase))
        {
            normalizedName = $"Convocatoria {normalizedName}";
        }
        return normalizedName.Contains(callYear.ToString(), StringComparison.Ordinal)
            ? normalizedName
            : $"{normalizedName} de {callYear}";
    }

    private static string BuildHtmlSignature() =>
        "<p>Atentamente,<br><br><strong>Edna Gómez Bustamante</strong><br>Vicerrectora de Docencia</p>";

    private static string BuildTextSignature() =>
        $"{Environment.NewLine}{Environment.NewLine}Atentamente,{Environment.NewLine}{Environment.NewLine}Edna Gómez Bustamante{Environment.NewLine}Vicerrectora de Docencia";
}
