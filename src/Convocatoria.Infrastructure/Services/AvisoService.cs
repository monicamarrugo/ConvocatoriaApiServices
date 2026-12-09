using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Entities;
using ConvocatoriaServices.Context.Application;
using Microsoft.EntityFrameworkCore;

namespace Convocatoria.Infrastructure.Services;

internal sealed class AvisoService(ApplicationDbContext context) : IAvisoService
{
    public async Task<IReadOnlyList<AvisoDto>> ListAsync(bool includeInactive, CancellationToken cancellationToken) =>
        await context.Set<Aviso>().AsNoTracking().Where(item => includeInactive || item.Activo)
            .OrderByDescending(item => item.FechaCreacion).ThenByDescending(item => item.Id)
            .Select(item => new AvisoDto(item.Id, item.Titulo, item.Descripcion, item.Activo, item.FechaCreacion, item.NombreArchivo))
            .ToListAsync(cancellationToken);

    public async Task<AvisoDto> CreateAsync(string title, string description, bool active, Guid userId, CancellationToken cancellationToken, AvisoAttachment? attachment = null)
    {
        Validate(title, description);
        var now = DateTimeOffset.UtcNow;
        var item = new Aviso { Titulo = title.Trim(), Descripcion = description.Trim(), Activo = active,
            FechaCreacion = now, FechaActualizacion = now, UsuarioCreacionId = userId, UsuarioActualizacionId = userId };
        context.Add(item);
        SetAttachment(item, attachment, false);
        await context.SaveChangesAsync(cancellationToken);
        return new(item.Id, item.Titulo, item.Descripcion, item.Activo, item.FechaCreacion, item.NombreArchivo);
    }

    public async Task<bool> UpdateAsync(long id, string title, string description, bool active, Guid userId, CancellationToken cancellationToken, AvisoAttachment? attachment = null, bool removeAttachment = false)
    {
        Validate(title, description);
        var item = await context.Set<Aviso>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (item is null) return false;
        item.Titulo = title.Trim(); item.Descripcion = description.Trim(); item.Activo = active;
        SetAttachment(item, attachment, removeAttachment);
        item.FechaActualizacion = DateTimeOffset.UtcNow; item.UsuarioActualizacionId = userId;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetActiveAsync(long id, bool active, Guid userId, CancellationToken cancellationToken)
    {
        var changed = await context.Set<Aviso>().Where(item => item.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(item => item.Activo, active).SetProperty(item => item.FechaActualizacion, DateTimeOffset.UtcNow)
            .SetProperty(item => item.UsuarioActualizacionId, userId), cancellationToken);
        return changed > 0;
    }

    private static void Validate(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200
            || string.IsNullOrWhiteSpace(description) || description.Trim().Length > 10000)
            throw new ArgumentException("Ingrese un título de hasta 200 caracteres y una descripción de hasta 10000 caracteres.");
    }

    public async Task<AvisoAttachment?> GetAttachmentAsync(long id, bool includeInactive, CancellationToken cancellationToken) =>
        await context.Set<Aviso>().AsNoTracking()
            .Where(item => item.Id == id && (includeInactive || item.Activo) && item.ContenidoArchivo != null)
            .Select(item => new AvisoAttachment(item.NombreArchivo!, item.ContenidoArchivo!))
            .SingleOrDefaultAsync(cancellationToken);

    private static void SetAttachment(Aviso item, AvisoAttachment? attachment, bool remove)
    {
        if (attachment is not null)
        {
            var name = Path.GetFileName(attachment.FileName.Replace('\\', '/'));
            if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name.Any(char.IsControl)
                || attachment.Content.Length == 0 || attachment.Content.Length > 10 * 1024 * 1024)
                throw new ArgumentException("El archivo debe tener un nombre válido y un tamaño máximo de 10 MB.");
            item.NombreArchivo = name; item.ContenidoArchivo = attachment.Content;
        }
        else if (remove) { item.NombreArchivo = null; item.ContenidoArchivo = null; }
    }
}
