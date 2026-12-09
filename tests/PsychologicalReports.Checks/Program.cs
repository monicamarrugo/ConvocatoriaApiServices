using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Convocatoria.Application.Abstractions;
using Convocatoria.Application.StageResults;
using Convocatoria.Domain.Entities;
using Convocatoria.Domain.Security;
using Convocatoria.Infrastructure.StageResults;
using ConvocatoriaServices.Context.Application;
using ConvocatoriaApiServices.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Ef_Postgres_Db") ?? throw new Exception("Local database required");
Check(new NpgsqlConnectionStringBuilder(connection).Host is "localhost" or "127.0.0.1" or "::1", "Local database only");
await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options);
if (args.Contains("--migrate")) await db.Database.ExecuteSqlRawAsync(File.ReadAllText("database/psychological_individual_report_migration.sql"));
await using var tx = await db.Database.BeginTransactionAsync();
var stage = await db.ConvocatoriasEtapa.Where(s => s.CodigoTipoEtapa == StageCodes.PsychologicalTest)
    .OrderByDescending(s => db.Inscripcion_Convocatorias.Count(r => r.codigo_convocatoria == s.CodigoConvocatoria)).FirstAsync();
stage.Activa = true; stage.FechaInicio = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)); stage.FechaFin = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
var minimumStage = await db.ConvocatoriasEtapa.SingleAsync(s => s.CodigoConvocatoria == stage.CodigoConvocatoria && s.CodigoTipoEtapa == StageCodes.MinimumRequirements);
var codes = await db.Inscripcion_Convocatorias.Where(r => r.codigo_convocatoria == stage.CodigoConvocatoria).Select(r => r.codigo).Take(2).ToArrayAsync();
Check(codes.Length == 2, "Two registrations required");
var userId = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM public.usuario LIMIT 1").SingleAsync();
var results = new List<ResultadoEtapa>();
foreach (var code in codes)
{
    var result = await db.ResultadosEtapa.Include(r => r.Rectificacion).SingleOrDefaultAsync(r => r.CodigoInscripcion == code && r.ConvocatoriaEtapaId == minimumStage.Id);
    if (result is null) { result = new() { CodigoInscripcion = code, ConvocatoriaEtapaId = minimumStage.Id, UsuarioEvaluadorId = userId, FechaResultado = DateTimeOffset.UtcNow, FechaActualizacion = DateTimeOffset.UtcNow }; db.ResultadosEtapa.Add(result); }
    result.Decision = StageDecisions.Admitted;
    if (result.Rectificacion is not null) result.Rectificacion.DecisionNueva = StageDecisions.Admitted;
    results.Add(result);
}
await db.Set<InformePsicologico>().Where(r => codes.Contains(r.CodigoInscripcion)).ExecuteDeleteAsync();
await db.SaveChangesAsync();
var beforeResults = await db.ResultadosEtapa.AsNoTracking().Where(r => r.ConvocatoriaEtapaId == stage.Id && codes.Contains(r.CodigoInscripcion)).Select(r => new { r.CodigoInscripcion, r.Decision }).ToArrayAsync();
var directory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "udc-psych-test-" + Guid.NewGuid().ToString("N")));
Directory.CreateDirectory(directory);
var builder = WebApplication.CreateBuilder(); builder.Logging.ClearProviders(); builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddSingleton(db);
builder.Services.AddSingleton(Options.Create(new StageDocumentOptions { ResultActsDirectory = directory }));
builder.Services.AddScoped(typeof(IPsychologicalTestService), Assembly.Load("Convocatoria.Infrastructure").GetType("Convocatoria.Infrastructure.StageResults.PsychologicalTestService", true)!);
builder.Services.AddControllers().AddApplicationPart(typeof(PruebaPsicologicaController).Assembly);
builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuth>("Test", _ => { });
builder.Services.AddAuthorization(options => options.AddPolicy(AuthorizationPolicyNames.PasswordChanged, p => p.RequireClaim(SecurityClaimNames.MustChangePassword, "false")));
await using var app = builder.Build(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers(); await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
http.DefaultRequestHeaders.Add("X-Test-User", userId.ToString());
void Role(string? role) { http.DefaultRequestHeaders.Remove("X-Test-Role"); if (role is not null) http.DefaultRequestHeaders.Add("X-Test-Role", role); }
string Url(string code) => $"/api/prueba-psicologica/aspirantes/{Uri.EscapeDataString(code)}/informe";
async Task<HttpResponseMessage> Upload(string code, string fileName, byte[] bytes)
{
    using var form = new MultipartFormDataContent(); form.Add(new ByteArrayContent(bytes), "document", fileName);
    return await http.PostAsync(Url(code), form);
}
var first = Encoding.ASCII.GetBytes("%PDF-1.4\nfirst\n%%EOF"); var second = Encoding.ASCII.GetBytes("%PDF-1.4\nsecond\n%%EOF");
try
{
    Check((await Upload(codes[0], "test.pdf", first)).StatusCode == HttpStatusCode.Unauthorized, "Anonymous upload allowed");
    foreach (var role in new[] { RoleNames.ComiteCentral, RoleNames.Evaluador, RoleNames.Aspirante })
    {
        Role(role);
        Check((await Upload(codes[0], "test.pdf", first)).StatusCode == HttpStatusCode.Forbidden, "Unauthorized role can upload");
        Check((await http.GetAsync(Url(codes[0]))).StatusCode == HttpStatusCode.Forbidden, "Unauthorized role can download");
    }
    Role(RoleNames.Psicologia);
    Check((await http.GetAsync(Url(codes[0]))).StatusCode == HttpStatusCode.NotFound, "Absent report not 404");
    Check((await Upload("MISSING-REGISTRATION", "test.pdf", first)).StatusCode == HttpStatusCode.BadRequest, "Unknown registration accepted");
    Check((await Upload(codes[0], "test.txt", first)).StatusCode == HttpStatusCode.BadRequest, "Wrong extension accepted");
    Check((await Upload(codes[0], "test.pdf", Encoding.ASCII.GetBytes("invalid"))).StatusCode == HttpStatusCode.BadRequest, "Invalid PDF accepted");
    Check((await Upload(codes[0], "test.pdf", [])).StatusCode == HttpStatusCode.BadRequest, "Empty report accepted");
    Check((await Upload(codes[0], "test.pdf", new byte[10 * 1024 * 1024 + 1])).StatusCode == HttpStatusCode.BadRequest, "Oversized report accepted");
    (await Upload(codes[0], "primero.pdf", first)).EnsureSuccessStatusCode();
    (await Upload(codes[1], "otro-aspirante.pdf", first)).EnsureSuccessStatusCode();
    Check((await http.GetByteArrayAsync(Url(codes[0]))).SequenceEqual(first), "Uploaded bytes differ");
    (await Upload(codes[0], "reemplazo.pdf", second)).EnsureSuccessStatusCode();
    Check((await http.GetByteArrayAsync(Url(codes[0]))).SequenceEqual(second), "Replacement not downloaded");
    Check((await http.GetByteArrayAsync(Url(codes[1]))).SequenceEqual(first), "Other applicant report changed");
    var dashboard = (await http.GetFromJsonAsync<PsychologicalTestDashboardDto>($"/api/prueba-psicologica?codigoConvocatoria={stage.CodigoConvocatoria}"))!;
    Check(dashboard.Applicants.Single(a => a.RegistrationCode == codes[0]).Report?.FileName == "reemplazo.pdf", "Report metadata missing");
    stage.Activa = false; await db.SaveChangesAsync();
    Check((await Upload(codes[0], "closed.pdf", first)).StatusCode == HttpStatusCode.BadRequest, "Closed stage accepted upload");
    (await http.GetAsync(Url(codes[0]))).EnsureSuccessStatusCode();
    stage.Activa = true; results[0].Decision = StageDecisions.NotAdmitted;
    if (results[0].Rectificacion is not null) results[0].Rectificacion!.DecisionNueva = StageDecisions.NotAdmitted;
    await db.SaveChangesAsync();
    Check((await Upload(codes[0], "ineligible.pdf", first)).StatusCode == HttpStatusCode.BadRequest, "Non-admitted applicant accepted");
    var afterResults = await db.ResultadosEtapa.AsNoTracking().Where(r => r.ConvocatoriaEtapaId == stage.Id && codes.Contains(r.CodigoInscripcion)).Select(r => new { r.CodigoInscripcion, r.Decision }).ToArrayAsync();
    Check(beforeResults.OrderBy(r => r.CodigoInscripcion).SequenceEqual(afterResults.OrderBy(r => r.CodigoInscripcion)), "Upload changed evaluation results");
    Role(RoleNames.Administrador); (await http.GetAsync(Url(codes[1]))).EnsureSuccessStatusCode();
    Check(Directory.GetFiles(directory, "*.pdf", SearchOption.AllDirectories).Length == 2, "Replacement left extra active files");
    Console.WriteLine("OK: roles, upload/download/replacement, applicant isolation, PDF/size validation, stage closure, eligibility and unchanged results.");
}
finally
{
    await app.StopAsync(); await tx.RollbackAsync();
    Check(directory.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase) && Path.GetFileName(directory).StartsWith("udc-psych-test-"), "Unsafe cleanup path");
    Directory.Delete(directory, true);
    Console.WriteLine("All test data rolled back and temporary files removed.");
}

sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Test-Role"].ToString();
        if (string.IsNullOrEmpty(role)) return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role), new Claim("sub", Request.Headers["X-Test-User"].ToString()), new Claim(SecurityClaimNames.MustChangePassword, "false")], "Test");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
    }
}
