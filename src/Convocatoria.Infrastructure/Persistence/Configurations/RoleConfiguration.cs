using Convocatoria.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Convocatoria.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("rol");
        builder.HasKey(role => role.Id).HasName("pk_rol");
        builder.Property(role => role.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(role => role.Name).HasColumnName("nombre").HasMaxLength(40).IsRequired();
        builder.Property(role => role.Description).HasColumnName("descripcion").HasMaxLength(200);
        builder.HasIndex(role => role.Name).IsUnique().HasDatabaseName("ux_rol_nombre");

        builder.HasData(
            new { Id = Guid.Parse("a1111111-1111-4111-8111-111111111111"), Name = RoleNames.Administrador, Description = "Administración completa del sistema" },
            new { Id = Guid.Parse("a2222222-2222-4222-8222-222222222222"), Name = RoleNames.ComiteCentral, Description = "Gestión y consolidación de la convocatoria" },
            new { Id = Guid.Parse("a3333333-3333-4333-8333-333333333333"), Name = RoleNames.Evaluador, Description = "Evaluación de aspirantes asignados" },
            new { Id = Guid.Parse("a4444444-4444-4444-8444-444444444444"), Name = RoleNames.Aspirante, Description = "Registro y seguimiento de la inscripción" },
            new { Id = Guid.Parse("a5555555-5555-4555-8555-555555555555"), Name = RoleNames.Psicologia, Description = "Evaluación de la prueba psicológica" });
    }
}
