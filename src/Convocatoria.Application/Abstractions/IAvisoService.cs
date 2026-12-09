namespace Convocatoria.Application.Abstractions;

public sealed record AvisoDto(long Id, string Titulo, string Descripcion, bool Activo, DateTimeOffset FechaCreacion, string? NombreArchivo = null);
public sealed record AvisoAttachment(string FileName, byte[] Content);

public interface IAvisoService
{
    Task<IReadOnlyList<AvisoDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<AvisoDto> CreateAsync(string title, string description, bool active, Guid userId, CancellationToken cancellationToken, AvisoAttachment? attachment = null);
    Task<bool> UpdateAsync(long id, string title, string description, bool active, Guid userId, CancellationToken cancellationToken, AvisoAttachment? attachment = null, bool removeAttachment = false);
    Task<AvisoAttachment?> GetAttachmentAsync(long id, bool includeInactive, CancellationToken cancellationToken);
    Task<bool> SetActiveAsync(long id, bool active, Guid userId, CancellationToken cancellationToken);
}
