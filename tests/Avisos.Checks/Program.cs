using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Convocatoria.Application.Abstractions;
using Convocatoria.Domain.Security;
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
if (args.Contains("--migrate")) await db.Database.ExecuteSqlRawAsync(File.ReadAllText("database/avisos_migration.sql"));
if (args.Contains("--migrate")) await db.Database.ExecuteSqlRawAsync(File.ReadAllText("database/aviso_attachment_migration.sql"));
await using var tx = await db.Database.BeginTransactionAsync();
var userId = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM public.usuario LIMIT 1").SingleAsync();
var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddSingleton(db);
builder.Services.AddScoped(typeof(IAvisoService), Assembly.Load("Convocatoria.Infrastructure").GetType("Convocatoria.Infrastructure.Services.AvisoService", true)!);
builder.Services.AddControllers().AddApplicationPart(typeof(AvisosController).Assembly);
builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuth>("Test", _ => { });
builder.Services.AddAuthorization(options => options.AddPolicy(AuthorizationPolicyNames.PasswordChanged, policy => policy.RequireClaim(SecurityClaimNames.MustChangePassword, "false")));
await using var app = builder.Build();
app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
http.DefaultRequestHeaders.Add("X-Test-User", userId.ToString());
void Role(string? role) { http.DefaultRequestHeaders.Remove("X-Test-Role"); if (role is not null) http.DefaultRequestHeaders.Add("X-Test-Role", role); }
async Task<HttpResponseMessage> SaveAttachment(long? id, byte[]? bytes, bool active = false, bool remove = false)
{
    using var form = new MultipartFormDataContent();
    form.Add(new StringContent("QA adjunto"), "titulo"); form.Add(new StringContent("Descripción"), "descripcion");
    form.Add(new StringContent(active.ToString()), "activo"); form.Add(new StringContent(remove.ToString()), "quitarArchivo");
    if (bytes is not null) form.Add(new ByteArrayContent(bytes), "archivo", "adjunto.txt");
    return id is null ? await http.PostAsync("/api/avisos/con-archivo", form) : await http.PutAsync($"/api/avisos/{id}/con-archivo", form);
}
try
{
    Check((await http.GetAsync("/api/avisos")).StatusCode == HttpStatusCode.OK, "Public list unavailable");
    Check((await http.GetAsync("/api/avisos/gestion")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous management allowed");
    Role(RoleNames.Evaluador);
    Check((await http.PostAsJsonAsync("/api/avisos", new { titulo = "QA", descripcion = "QA" })).StatusCode == HttpStatusCode.Forbidden, "Unit commission can create notices");
    Role(RoleNames.ComiteCentral);
    Check((await http.PostAsJsonAsync("/api/avisos", new { titulo = "  ", descripcion = "QA" })).StatusCode == HttpStatusCode.BadRequest, "Whitespace title accepted");
    Check((await http.PostAsJsonAsync("/api/avisos", new { titulo = "QA", descripcion = new string('x',10001) })).StatusCode == HttpStatusCode.BadRequest, "Oversized description accepted");
    var response = await http.PostAsJsonAsync("/api/avisos", new { titulo = " QA aviso ", descripcion = "Primera línea\nSegunda línea <script>literal</script>", activo = false });
    response.EnsureSuccessStatusCode();
    var notice = (await response.Content.ReadFromJsonAsync<AvisoDto>())!;
    Check(notice.Titulo == "QA aviso" && !notice.Activo, "Notice fields not saved correctly");
    Check((await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos/gestion"))!.Any(n => n.Id == notice.Id), "Management does not show inactive notice");
    Role(null);
    Check(!(await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos?includeInactive=true"))!.Any(n => n.Id == notice.Id), "Inactive notice leaked");
    Role(RoleNames.Evaluador);
    Check((await http.GetAsync("/api/avisos/gestion")).StatusCode == HttpStatusCode.Forbidden, "Unit can list drafts");
    Check((await http.PutAsJsonAsync($"/api/avisos/{notice.Id}", new { titulo = "QA", descripcion = "QA", activo = true })).StatusCode == HttpStatusCode.Forbidden, "Unit can edit notices");
    Check((await http.PatchAsJsonAsync($"/api/avisos/{notice.Id}/estado", new { activo = true })).StatusCode == HttpStatusCode.Forbidden, "Unit can publish notices");
    Role(RoleNames.ComiteCentral);
    (await http.PatchAsJsonAsync($"/api/avisos/{notice.Id}/estado", new { activo = true })).EnsureSuccessStatusCode();
    Role(null);
    Check((await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos"))!.Any(n => n.Id == notice.Id && n.Descripcion.Contains('\n')), "Active notice missing or newlines lost");
    Role(RoleNames.ComiteCentral);
    (await http.PutAsJsonAsync($"/api/avisos/{notice.Id}", new { titulo = "QA editado", descripcion = "Nueva descripción", activo = true })).EnsureSuccessStatusCode();
    Check((await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos"))!.Single(n => n.Id == notice.Id).Titulo == "QA editado", "Edit not reflected publicly");
    (await http.PatchAsJsonAsync($"/api/avisos/{notice.Id}/estado", new { activo = false })).EnsureSuccessStatusCode();
    Role(null);
    Check(!(await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos"))!.Any(n => n.Id == notice.Id), "Deactivated notice still visible");
    Role(RoleNames.Administrador);
    Check((await http.GetAsync("/api/avisos/gestion")).StatusCode == HttpStatusCode.OK, "Admin management unavailable");
    Check((await http.PatchAsJsonAsync("/api/avisos/9223372036854775807/estado", new { activo = true })).StatusCode == HttpStatusCode.NotFound, "Missing notice must return 404");
    Role(RoleNames.Evaluador);
    Check((await SaveAttachment(null, [1,2,3])).StatusCode == HttpStatusCode.Forbidden, "Unit can upload attachment");
    Role(RoleNames.ComiteCentral);
    Check((await SaveAttachment(null, [])).StatusCode == HttpStatusCode.BadRequest, "Empty attachment accepted");
    Check((await SaveAttachment(null, new byte[10 * 1024 * 1024 + 1])).StatusCode == HttpStatusCode.BadRequest, "Oversized attachment accepted");
    var created = await SaveAttachment(null, [1,2,3]); created.EnsureSuccessStatusCode();
    var attached = (await created.Content.ReadFromJsonAsync<AvisoDto>())!;
    Check(attached.NombreArchivo == "adjunto.txt", "Attachment filename missing");
    Check((await http.GetByteArrayAsync($"/api/avisos/gestion/{attached.Id}/archivo")).SequenceEqual(new byte[]{1,2,3}), "Draft download wrong");
    Role(null);
    Check((await http.GetAsync($"/api/avisos/{attached.Id}/archivo")).StatusCode == HttpStatusCode.NotFound, "Draft attachment public");
    Check((await http.GetAsync($"/api/avisos/gestion/{attached.Id}/archivo")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous draft download");
    Role(RoleNames.ComiteCentral);
    (await SaveAttachment(attached.Id, [4,5], true)).EnsureSuccessStatusCode();
    (await http.PutAsJsonAsync($"/api/avisos/{attached.Id}", new { titulo = "Editado", descripcion = "Preservar adjunto", activo = true })).EnsureSuccessStatusCode();
    Role(null);
    var download = await http.GetAsync($"/api/avisos/{attached.Id}/archivo"); download.EnsureSuccessStatusCode();
    Check((await download.Content.ReadAsByteArrayAsync()).SequenceEqual(new byte[]{4,5}), "Replacement or preserve failed");
    Check(download.Content.Headers.ContentDisposition?.DispositionType == "attachment", "Not served as download");
    Role(RoleNames.ComiteCentral);
    (await SaveAttachment(attached.Id, null, true, true)).EnsureSuccessStatusCode();
    Check((await http.GetAsync($"/api/avisos/{attached.Id}/archivo")).StatusCode == HttpStatusCode.NotFound, "Removed attachment remains");
    Check((await http.GetFromJsonAsync<AvisoDto[]>("/api/avisos"))!.Single(n => n.Id == attached.Id).NombreArchivo is null, "Removed metadata remains");
    Console.WriteLine("OK: attachment creation, replacement, preservation, removal, size limits, draft privacy and public download.");
    Console.WriteLine("OK: public visibility, create/edit/activate/deactivate, input validation, anonymous/unit denial, central/admin access.");
}
finally { await app.StopAsync(); await tx.RollbackAsync(); Console.WriteLine("All test notices rolled back; no real notice published."); }

sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Test-Role"].ToString();
        if (string.IsNullOrEmpty(role)) return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role), new Claim("sub", Request.Headers["X-Test-User"].ToString()), new Claim(SecurityClaimNames.MustChangePassword, "false")], "Test");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
    }
}
