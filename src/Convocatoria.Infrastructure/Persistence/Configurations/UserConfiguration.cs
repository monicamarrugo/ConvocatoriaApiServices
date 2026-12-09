using Convocatoria.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Convocatoria.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("usuario");
        builder.HasKey(user => user.Id).HasName("pk_usuario");
        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(user => user.UserName).HasColumnName("nombre_usuario").HasMaxLength(80).IsRequired();
        builder.Property(user => user.NormalizedUserName).HasColumnName("nombre_usuario_normalizado").HasMaxLength(80).IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        builder.Property(user => user.NormalizedEmail).HasColumnName("email_normalizado").HasMaxLength(254).IsRequired();
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").HasMaxLength(500).IsRequired();
        builder.Property(user => user.IsActive).HasColumnName("activo").HasDefaultValue(true);
        builder.Property(user => user.MustChangePassword).HasColumnName("debe_cambiar_password").HasDefaultValue(false);
        builder.Property(user => user.CreatedAtUtc).HasColumnName("fecha_creacion");
        builder.Property(user => user.LastLoginAtUtc).HasColumnName("ultimo_acceso");
        builder.Property(user => user.CommissionId).HasColumnName("id_comision");
        builder.Property(user => user.ParticipantIdentification).HasColumnName("identificacion_participante").HasMaxLength(20);

        builder.HasIndex(user => user.NormalizedUserName).IsUnique().HasDatabaseName("ux_usuario_nombre_normalizado");
        builder.HasIndex(user => user.NormalizedEmail).IsUnique().HasDatabaseName("ux_usuario_email_normalizado");
        builder.HasIndex(user => user.CommissionId).HasDatabaseName("ix_usuario_comision");
        builder.HasIndex(user => user.ParticipantIdentification).HasDatabaseName("ix_usuario_participante");
    }
}
