using Convocatoria.Application.Abstractions;
using Convocatoria.Application.Users;
using Convocatoria.Domain.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Convocatoria.Infrastructure.Authentication;

internal sealed class BootstrapAdminHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<BootstrapAdminOptions> options,
    ILogger<BootstrapAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        if (await repository.AnyAsync(cancellationToken))
        {
            logger.LogInformation("BootstrapAdmin está habilitado, pero ya existen usuarios; no se creó ninguno.");
            return;
        }

        var service = scope.ServiceProvider.GetRequiredService<UserManagementService>();
        var request = new CreateUserRequest(
            options.Value.UserName,
            options.Value.Email,
            options.Value.Password,
            [RoleNames.Administrador],
            MustChangePassword: true);
        var result = await service.CreateAsync(request, cancellationToken);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"No fue posible crear el administrador inicial: {result.Error}");
        }

        logger.LogWarning("Se creó el administrador inicial {UserName}. Deshabilite BootstrapAdmin inmediatamente.", options.Value.UserName);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
