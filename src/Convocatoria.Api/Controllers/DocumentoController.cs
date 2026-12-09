using Convocatoria.Infrastructure.StageResults;
﻿using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System.IO.Compression;
using System.Security.Cryptography;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.Documents;
using Microsoft.AspNetCore.Authorization;
using Convocatoria.Domain.Security;

namespace ConvocatoriaApiServices.Controllers
{
    [Route("/api/[controller]")]
    public class DocumentoController : ControllerBase
    {
        private const int MaxDocumentBytes = 15 * 1024 * 1024;
        private const int MaxUploadRequestBytes = MaxDocumentBytes + 1024 * 1024;

        private readonly IWebHostEnvironment _environment;
        private IDocumentoService _documentoService;
        private readonly IConfiguration _configuration;
        private IInscripcionService _inscripcionService;
        private readonly IApplicantNotificationService _notifications;
        private readonly ILogger<DocumentoController> _logger;
        private readonly IConvocatoriaService _convocatoriaService;
        private readonly ICommissionScopeService _commissionScope;
        public DocumentoController(IWebHostEnvironment environment, IDocumentoService documentoService,
            IConfiguration configuration, IInscripcionService inscripcionService,
            IApplicantNotificationService notifications, ILogger<DocumentoController> logger,
            IConvocatoriaService convocatoriaService,
            ICommissionScopeService commissionScope)
        {
            _environment = environment;
            this._documentoService = documentoService;
            _configuration = configuration;
            _inscripcionService = inscripcionService;
            _notifications = notifications;
            _logger = logger;
            _convocatoriaService = convocatoriaService;
            _commissionScope = commissionScope;
        }

        [HttpPost("subir2")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> UploadDocumento([FromBody] DocumentoUploadedDto datosDocumento)
        {
            return await UploadFileWithProperties(datosDocumento);
        }

        [HttpPost("subir")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> UploadFileWithProperties([FromForm] DocumentoUploadedDto datosDocumento)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                var file = datosDocumento.archivo ?? (Request.HasFormContentType ? Request.Form.Files.GetFile("file") : null);
                if (file is null) return BadRequest(new { message = "Seleccione un PDF." });
                if (file.Length > 0)
                {
                    datosDocumento.codigoInscripcion = datosDocumento.codigoInscripcion.ToUpper();
                    var availability = _convocatoriaService.GetDocumentUploadAvailability(datosDocumento.codigoInscripcion);
                    if (!availability.RegistrationExists)
                    {
                        rta.error = "SI";
                        rta.errorDetail = "¡No se encontró el código de registro!";
                        return Ok(rta);
                    }
                    if (!availability.CanModify)
                    {
                        return StatusCode(StatusCodes.Status403Forbidden, new { message = availability.BlockingReason });
                    }
                    await using var input = file.OpenReadStream();
                    var validation = await ApplicantPdfValidator.ValidateAsync(input, file.FileName, file.Length, MaxDocumentBytes, HttpContext.RequestAborted);
                    if (validation.Bytes is null)
                    {
                        rta.error = "SI";
                        rta.errorDetail = validation.Error;
                        rta.mensaje = validation.Error;
                        return Ok(rta);
                    }
                    var safeName = ApplicantPdfValidator.SafeOriginalName(file.FileName);
                    var dirUploads = _configuration.GetSection("CustomProperties").GetValue<String>("DirUploads");
                    var dirInscripcion = Path.Combine(dirUploads, "DocumentosConvocatoria",
                        datosDocumento.codigoInscripcion);
                    if (!Directory.Exists(dirInscripcion))
                    {
                        Directory.CreateDirectory(dirInscripcion);
                    }

                    var filePath = Path.Combine(dirUploads, "DocumentosConvocatoria", 
                        datosDocumento.codigoInscripcion, safeName);

                    if (System.IO.File.Exists(filePath))
                    {
                        rta.error = "SI";
                        rta.errorDetail = "Ya existe un archivo con ese nombre en esta inscripción. Cambie el nombre del nuevo archivo para conservar ambos documentos.";
                        return Ok(rta);
                    }

                    using (var stream = new FileStream(filePath, FileMode.CreateNew))
                    {
                        await stream.WriteAsync(validation.Bytes, HttpContext.RequestAborted);
                    }
                    datosDocumento.ruta = safeName;
                    var respuestaDocumento = this._documentoService.SaveDocumento(datosDocumento);
                    if (respuestaDocumento.error == "SI") System.IO.File.Delete(filePath);
                    return Ok(respuestaDocumento);
                }
                return BadRequest("No file was uploaded.");
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail= ex.Message;
                return Ok(rta);
            }
        }

        [HttpPost("cerrar-sesion-carga")]
        public async Task<IActionResult> CloseDocumentUploadSession(
            [FromBody] CerrarSesionDocumentosRequest request,
            CancellationToken cancellationToken)
        {
            var registrationCode = request.CodigoInscripcion.Trim().ToUpperInvariant();
            var documentTypes = request.TiposDocumento
                .Where(document => !string.IsNullOrWhiteSpace(document))
                .Select(document => document.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (documentTypes.Length == 0)
            {
                return BadRequest(new { message = "No hay documentos cargados durante la sesión." });
            }

            try
            {
                var registration = _inscripcionService.FindInscripcion(registrationCode);
                if (registration?.Participante is null || string.IsNullOrWhiteSpace(registration.Participante.email))
                {
                    return NotFound(new { message = "No se encontró la inscripción o su correo electrónico." });
                }

                var allUploadedDocumentTypes = _documentoService.ListDocumento(registrationCode)
                    .Select(document =>
                    {
                        var typeName = document.TipoDocumento?.nombre
                            ?? document.TipoDocumento?.descripcion
                            ?? document.tipo_documento;
                        var subtypeName = string.IsNullOrWhiteSpace(document.subtipo_documento)
                            ? null
                            : document.TipoDocumento?.Subtipos?
                                .FirstOrDefault(subtype => subtype.codigo == document.subtipo_documento)?.nombre;

                        return string.IsNullOrWhiteSpace(subtypeName)
                            ? typeName
                            : $"{typeName} - {subtypeName}";
                    })
                    .Where(document => !string.IsNullOrWhiteSpace(document))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(document => document, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                await _notifications.DocumentUploadSessionClosedAsync(
                    registration.Participante.email,
                    $"{registration.Participante.nombres} {registration.Participante.apellidos}".Trim(),
                    registrationCode,
                    registration.Convocatoria?.nombre ?? "Convocatoria",
                    registration.Convocatoria?.fecha_inicio.Year ?? DateTime.Today.Year,
                    documentTypes,
                    allUploadedDocumentTypes,
                    cancellationToken);
                return Ok(new { message = "Sesión de carga cerrada y notificación procesada." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el resumen de carga de la inscripción {RegistrationCode}.", registrationCode);
                return StatusCode(StatusCodes.Status502BadGateway, new { message = "No fue posible enviar el correo de confirmación." });
            }
        }

        [HttpPost("iniciar-sesion-carga")]
        public IActionResult StartDocumentUploadSession([FromBody] IniciarSesionDocumentosRequest request)
        {
            var registrationCode = request.CodigoInscripcion.Trim().ToUpperInvariant();
            var registration = _inscripcionService.FindInscripcion(registrationCode);
            if (registration?.Participante is null
                || !string.Equals(
                    registration.Participante.email?.Trim(),
                    request.Email?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new { message = "No fue posible validar el código de registro y el correo electrónico." });
            }
            var availability = _convocatoriaService.GetDocumentUploadAvailability(registrationCode);

            return Ok(new
            {
                codigoInscripcion = registrationCode,
                finalizada = availability.IsFinalized,
                codigoConvocatoria = registration.codigo_convocatoria,
                convocatoriaHabilitada = availability.IsCallOpen,
                puedeModificar = availability.CanModify,
                motivoBloqueo = availability.BlockingReason
            });
        }

        [HttpPost("finalizar-inscripcion")]
        public async Task<IActionResult> FinalizeRegistration(
            [FromBody] FinalizarInscripcionRequest request,
            CancellationToken cancellationToken)
        {
            var registrationCode = request.CodigoInscripcion.Trim().ToUpperInvariant();
            var registration = _inscripcionService.FindInscripcion(registrationCode);
            var availability = _convocatoriaService.GetDocumentUploadAvailability(registrationCode);
            if (!availability.RegistrationExists)
            {
                return BadRequest(new { message = "No se encontró la inscripción." });
            }
            if (!availability.IsCallOpen)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "La convocatoria no se encuentra habilitada para finalizar la inscripción."
                });
            }

            var result = _documentoService.FinalizeRegistration(registrationCode);
            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = result.ErrorMessage,
                    documentosObligatoriosFaltantes = result.MissingRequiredDocumentTypes
                });
            }

            if (result.AlreadyFinalized)
            {
                return Ok(new
                {
                    finalizada = true,
                    correoEnviado = false,
                    message = "La inscripción ya se encontraba finalizada."
                });
            }

            try
            {
                await _notifications.RegistrationFinalizedAsync(
                    result.Email,
                    result.FullName,
                    registrationCode,
                    registration?.Convocatoria?.nombre ?? "Convocatoria",
                    registration?.Convocatoria?.fecha_inicio.Year ?? DateTime.Today.Year,
                    result.UploadedDocumentTypes,
                    cancellationToken);
                return Ok(new
                {
                    finalizada = true,
                    correoEnviado = true,
                    message = "Inscripción finalizada correctamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "La inscripción {RegistrationCode} fue finalizada, pero no se pudo enviar el correo.", registrationCode);
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    finalizada = true,
                    correoEnviado = false,
                    message = "La inscripción quedó finalizada, pero no fue posible enviar el correo de confirmación."
                });
            }
        }

        [HttpPost("eliminar")]
        public async Task<IActionResult> DeleteFile([FromForm] DocumentoUploadedDto datosDocumento)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
               
                    datosDocumento.codigoInscripcion = datosDocumento.codigoInscripcion.ToUpper();
                    var availability = _convocatoriaService.GetDocumentUploadAvailability(datosDocumento.codigoInscripcion);
                    if (!availability.RegistrationExists)
                    {
                        rta.error = "SI";
                        rta.errorDetail = "¡No se encontró el código de registro!";
                        return Ok(rta);
                    }
                    if (!availability.CanModify)
                    {
                        return StatusCode(StatusCodes.Status403Forbidden, new { message = availability.BlockingReason });
                    }
                    var dirUploads = _configuration.GetSection("CustomProperties").GetValue<String>("DirUploads");
                    var respuestaDelete = this._documentoService.DeleteDocumento(datosDocumento.idDocumento);

                    if (respuestaDelete)
                    {
                        rta.error = "NO";
                        rta.mensaje = "¡Documento eliminado exitosamente!";
                    }
                    return Ok(rta);
                
            }
            catch (Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return Ok(rta);
            }
        }
        [HttpPost("descargar")]
        public IActionResult DownloadFile(string fileName)
        {
            if (String.IsNullOrEmpty(fileName)) {
                return BadRequest("Nombre de archivo es nulo");
            }
            // Ruta completa al archivo en el servidor (puede variar según tu aplicación)
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "uploads", fileName);

            // Comprobar si el archivo existe
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            var mimeType = "application/pdf"; // Cambiar según el tipo de archivo

            return File(fileStream, mimeType, fileName);
        }

        [HttpPost("descargarDocumentos")]
        [Authorize(Roles = RoleNames.Administrador + "," + RoleNames.ComiteCentral + "," + RoleNames.Evaluador, Policy = AuthorizationPolicyNames.PasswordChanged)]
        public async Task<IActionResult> DescargarZip(string codigoInscripcion)
        {
            if (!_commissionScope.CanAccessRegistration(codigoInscripcion))
            {
                return Forbid();
            }

            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                if (!this._inscripcionService.ExistsInscripcion(codigoInscripcion))
                {
                    rta.error = "SI";
                    rta.errorDetail = "¡No se encontró el código de registro!";
                    return NotFound(rta);
                }
                var dirUploads = _configuration.GetSection("CustomProperties").GetValue<String>("DirUploads");
                if (string.IsNullOrWhiteSpace(dirUploads))
                {
                    rta.error = "SI";
                    rta.errorDetail = "No se encuentra configurado el directorio de documentos.";
                    return StatusCode(StatusCodes.Status500InternalServerError, rta);
                }

                var dirInscripcion = Path.Combine(dirUploads, "DocumentosConvocatoria",
                    codigoInscripcion);
                if (!Directory.Exists(dirInscripcion))
                {
                    rta.error = "SI";
                    rta.errorDetail = "¡No se encontró archivos para el código de registro!";
                    return NotFound(rta);
                }
                List<Documento> documentos = _documentoService.ListDocumento(codigoInscripcion);
                if (documentos.Count == 0)
                {
                    rta.error = "SI";
                    rta.errorDetail = "¡No se encontró archivos para el código de registro!";
                    return NotFound(rta);
                }

                var documentosDisponibles = documentos
                    .Where(documento => !string.IsNullOrWhiteSpace(documento.contenido))
                    .Select(documento => new
                    {
                        Documento = documento,
                        Ruta = Path.Combine(dirInscripcion, documento.contenido)
                    })
                    .Where(item => System.IO.File.Exists(item.Ruta))
                    .ToList();

                if (documentosDisponibles.Count == 0)
                {
                    rta.error = "SI";
                    rta.errorDetail = "Existen registros de documentos, pero no se encontraron los archivos físicos para descargar.";
                    return NotFound(rta);
                }

                await using var zipStream = new MemoryStream();
                using (var zipArchive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
                {
                    foreach (var item in documentosDisponibles)
                    {
                        var directorioTipo = SanitizeZipPathSegment(
                            item.Documento.TipoDocumento.nombre ?? item.Documento.tipo_documento,
                            70);
                        var nombreArchivo = SanitizeZipFileName(item.Documento.contenido, 120);
                        var directorioEnZip = zipArchive.CreateEntry(
                            $"{directorioTipo}/{item.Documento.id_documento}_{nombreArchivo}",
                            CompressionLevel.Fastest);
                        using var stream = directorioEnZip.Open();
                        using var fileStream = new FileStream(item.Ruta, FileMode.Open, FileAccess.Read);
                        await fileStream.CopyToAsync(stream);
                    }
                }

                var zipBytes = zipStream.ToArray();
                using (var validationStream = new MemoryStream(zipBytes, writable: false))
                using (var validationArchive = new ZipArchive(validationStream, ZipArchiveMode.Read))
                {
                    if (validationArchive.Entries.Count == 0)
                    {
                        rta.error = "SI";
                        rta.errorDetail = "No fue posible agregar archivos válidos al archivo ZIP.";
                        return StatusCode(StatusCodes.Status500InternalServerError, rta);
                    }
                }

                // Enviar el archivo ZIP como respuesta HTTP
                return File(zipBytes, "application/zip", $"{codigoInscripcion}.zip");
            }
            catch (Exception ex)
            {
                // Manejar errores si es necesario
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        private static string SanitizeZipPathSegment(string? value, int maxLength)
        {
            var invalidCharacters = Path.GetInvalidFileNameChars()
                .Concat(['/', '\\'])
                .ToHashSet();
            var sanitized = new string((value ?? string.Empty)
                .Select(character => invalidCharacters.Contains(character) ? '_' : character)
                .ToArray())
                .Trim()
                .TrimEnd('.');

            if (string.IsNullOrWhiteSpace(sanitized))
            {
                sanitized = "Documento";
            }

            return sanitized.Length <= maxLength ? sanitized : sanitized[..maxLength].TrimEnd();
        }

        private static string SanitizeZipFileName(string fileName, int maxLength)
        {
            var extension = Path.GetExtension(fileName);
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var availableNameLength = Math.Max(1, maxLength - extension.Length);
            var sanitizedName = SanitizeZipPathSegment(nameWithoutExtension, availableNameLength);
            return $"{sanitizedName}{extension}";
        }


        [HttpGet("listar")]
        public IActionResult GetListDocumento([FromQuery] string codigoInscripcion)
        {
            RtaTransaccion rta = new RtaTransaccion();
            try
            {
                List<DocumentoResponseDto> listaDocumento = new List<DocumentoResponseDto>();
                var documentos = this._documentoService.ListDocumento(codigoInscripcion);
                documentos.ForEach(documento => {

                    listaDocumento.Add(
                    new DocumentoResponseDto
                    {
                        idDocumento = documento.id_documento,
                        contenido = documento.contenido,
                        tipoDocumento = documento.tipo_documento,
                        subtipoDocumento = documento.subtipo_documento != null? documento.subtipo_documento: string.Empty ,
                        nombreSubtipoDocumento = !string.IsNullOrEmpty(documento.subtipo_documento)
                        ? documento.TipoDocumento?.Subtipos?
                            .FirstOrDefault(x => x.codigo == documento.subtipo_documento)?.nombre ?? string.Empty
                        : string.Empty,
                        descTipodocumento = documento.TipoDocumento.nombre
                    }
                    );
                    }
                    );
                rta.error = "NO";
                rta.respuesta = JsonConvert.SerializeObject(listaDocumento);
                return Ok(listaDocumento);
            }
            catch(Exception ex)
            {
                rta.error = "SI";
                rta.errorDetail= ex.Message;
                return Ok(rta);
            }
           
        }
    }
}

