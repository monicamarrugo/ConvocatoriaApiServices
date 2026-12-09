using Convocatoria.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Convocatoria.Infrastructure.Persistence.Configurations;

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("usuario_rol");
        builder.HasKey(userRole => new { userRole.UserId, userRole.RoleId }).HasName("pk_usuario_rol");
        builder.Property(userRole => userRole.UserId).HasColumnName("usuario_id");
        builder.Property(userRole => userRole.RoleId).HasColumnName("rol_id");
        builder.HasOne(userRole => userRole.User).WithMany(user => user.UserRoles).HasForeignKey(userRole => userRole.UserId);
        builder.HasOne(userRole => userRole.Role).WithMany(role => role.UserRoles).HasForeignKey(userRole => userRole.RoleId);
    }
}
