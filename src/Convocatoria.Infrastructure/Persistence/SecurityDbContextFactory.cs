using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Convocatoria.Infrastructure.Persistence;

public sealed class SecurityDbContextFactory : IDesignTimeDbContextFactory<SecurityDbContext>
{
    public SecurityDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SecurityDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=udc_convocatoria;Username=postgres;Password=design-time-only",
                npgsql => npgsql.MigrationsHistoryTable("__SecurityMigrationsHistory"))
            .Options;

        return new SecurityDbContext(options);
    }
}
