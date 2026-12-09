using Convocatoria.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Convocatoria.Infrastructure.Persistence.Configurations;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_token");
        builder.HasKey(token => token.Id).HasName("pk_refresh_token");
        builder.Property(token => token.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(token => token.UserId).HasColumnName("usuario_id");
        builder.Property(token => token.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(token => token.CreatedAtUtc).HasColumnName("fecha_creacion");
        builder.Property(token => token.ExpiresAtUtc).HasColumnName("fecha_expiracion");
        builder.Property(token => token.RevokedAtUtc).HasColumnName("fecha_revocacion");
        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("ux_refresh_token_hash");
        builder.HasIndex(token => new { token.UserId, token.ExpiresAtUtc }).HasDatabaseName("ix_refresh_token_usuario_expiracion");
        builder.HasOne(token => token.User).WithMany(user => user.RefreshTokens).HasForeignKey(token => token.UserId);
    }
}
