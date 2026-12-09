using Convocatoria.Application.Authentication;
using Convocatoria.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Convocatoria.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthenticationService>();
        services.AddScoped<UserManagementService>();
        return services;
    }
}
