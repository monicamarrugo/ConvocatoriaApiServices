using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Convocatoria.Application.Abstractions;
using ConvocatoriaApiServices.Services;
using ConvocatoriaApiServices.Services.Interfaces;
using Convocatoria.Domain.Security;
using Convocatoria.Infrastructure.Authentication;
using Convocatoria.Infrastructure.Authorization;
using Convocatoria.Infrastructure.Email;
using Convocatoria.Infrastructure.Persistence;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Convocatoria.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Ef_Postgres_Db")
            ?? throw new InvalidOperationException("No se configuró ConnectionStrings:Ef_Postgres_Db.");

        services.AddDbContext<SecurityDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__SecurityMigrationsHistory")));

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHttpContextAccessor();
        services.AddScoped<ICommissionScopeService, CommissionScopeService>();
        services.AddScoped<IAvisoService, Convocatoria.Infrastructure.Services.AvisoService>();
        services.AddScoped<IConvocatoriaService, ConvocatoriaService>();
        services.AddScoped<IComisionConvocatoriaService, ComisionConvocatoriaService>();
        services.AddScoped<IInscripcionService, InscripicionService>();
        services.AddScoped<IDocumentoService, DocumentoService>();
        services.AddScoped<IListasTiposBasicosService, ListasTiposBasicosService>();
        services.AddOptions<StageDocumentOptions>()
            .Bind(configuration.GetSection(StageDocumentOptions.SectionName))
            .Validate(options => options.MaxActSizeBytes > 0, "StageDocuments:MaxActSizeBytes debe ser mayor que cero.")
            .Validate(options => options.MaxPublicDocumentSizeBytes > 0, "StageDocuments:MaxPublicDocumentSizeBytes debe ser mayor que cero.")
            .Validate(options => options.MaxConsolidatedActSizeBytes > 0, "StageDocuments:MaxConsolidatedActSizeBytes debe ser mayor que cero.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.InstitutionalLogoPath),
                "StageDocuments:InstitutionalLogoPath es obligatorio.")
            .ValidateOnStart();
        services.AddScoped<IStageResultService, StageResultService>();
        services.AddScoped<IConsolidatedActService, ConsolidatedActService>();
        services.AddScoped<IPsychologicalTestService, PsychologicalTestService>();
        services.AddScoped<IResumeEvaluationService, ResumeEvaluationService>();
        services.AddScoped<IAcademicCompetencyService, AcademicCompetencyService>();
        services.AddScoped<IStagePublicationService, StagePublicationService>();
        services.AddScoped<IPublicResultsService, PublicResultsService>();
        services.AddOptions<PublicResultsSessionOptions>()
            .Bind(configuration.GetSection(PublicResultsSessionOptions.SectionName))
            .Validate(options => options.SessionMinutes is >= 5 and <= 120, "PublicResults:SessionMinutes debe estar entre 5 y 120.")
            .ValidateOnStart();
        services.AddSingleton<IPublicResultsTokenService, PublicResultsTokenService>();
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (!string.IsNullOrWhiteSpace(options.Host) &&
                 options.Port is > 0 and <= 65535 &&
                 !string.IsNullOrWhiteSpace(options.UserName) &&
                 !string.IsNullOrWhiteSpace(options.Password) &&
                 !string.IsNullOrWhiteSpace(options.FromAddress)),
                "La configuración SMTP está incompleta.")
            .ValidateOnStart();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IMailRecoveryService, MailRecoveryService>();
        services.AddScoped<IApplicantNotificationService, ApplicantNotificationService>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer es obligatorio.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "Jwt:Audience es obligatorio.")
            .Validate(options => Encoding.UTF8.GetByteCount(options.SigningKey) >= 32, "Jwt:SigningKey debe tener al menos 32 bytes.")
            .ValidateOnStart();

        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = JwtRegisteredClaimNames.UniqueName,
                    RoleClaimType = SecurityClaimNames.Role
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                AuthorizationPolicyNames.PasswordChanged,
                policy => policy.RequireAssertion(context =>
                    context.User.Claims.Any(claim =>
                        claim.Type == SecurityClaimNames.MustChangePassword &&
                        bool.TryParse(claim.Value, out var mustChangePassword) &&
                        !mustChangePassword)));
        });
        services.AddOptions<BootstrapAdminOptions>()
            .Bind(configuration.GetSection(BootstrapAdminOptions.SectionName))
            .Validate(
                options => !options.Enabled ||
                    (!string.IsNullOrWhiteSpace(options.UserName) &&
                     !string.IsNullOrWhiteSpace(options.Email) &&
                     options.Password.Length >= 12),
                "BootstrapAdmin requiere usuario, correo y contraseña de al menos 12 caracteres cuando está habilitado.")
            .ValidateOnStart();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddHostedService<BootstrapAdminHostedService>();
        return services;
    }
}
