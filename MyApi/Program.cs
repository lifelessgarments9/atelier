using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using MyApi.Models;
using MyApi.Services;

var builder = WebApplication.CreateBuilder(args);
var connection = RuntimeSettings.DatabaseConnection(builder.Configuration);
var botSettings = RuntimeSettings.Telegram(builder.Configuration);
if (builder.Configuration.GetValue<bool>("REQUIRE_TELEGRAM") && !botSettings.Enabled)
    throw new InvalidOperationException("Set BOT_TOKEN, BOT_USERNAME and BOT_WEBHOOK_SECRET.");

builder.Services.AddDbContext<AtelierContext>(options => options.UseNpgsql(connection));
builder.Services.AddControllers();
builder.Services.AddSingleton(botSettings);
builder.Services.AddHttpClient<TelegramService>(client =>
{
    client.BaseAddress = new Uri("https://api.telegram.org");
    client.Timeout = TimeSpan.FromSeconds(10);
}).RemoveAllLoggers();

var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Atelier");
if (builder.Configuration["KEYS_PATH"] is { Length: > 0 } keysPath)
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

var secureCookie = builder.Configuration.GetValue("SECURE_COOKIE", !builder.Environment.IsDevelopment());
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "atelier.session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookie ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    options.Events.OnValidatePrincipal = async ctx =>
    {
        var db = ctx.HttpContext.RequestServices.GetRequiredService<AtelierContext>();
        var id = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = ctx.Principal?.FindFirstValue(ClaimTypes.Role);
        var user = int.TryParse(id, out var userId)
            ? await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, ctx.HttpContext.RequestAborted)
            : null;
        if (user is not { IsActive: true, IsTelegramVerified: true } || user.Role != role)
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync();
        }
    };
});
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 12,
            Window = TimeSpan.FromMinutes(1)
        }));
});
builder.Services.AddProblemDetails();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    if (IPAddress.TryParse(builder.Configuration["TRUSTED_PROXY_IP"], out var proxy))
        options.KnownProxies.Add(proxy);
});

var app = builder.Build();
var webhookCommand = Array.IndexOf(args, "--set-telegram-webhook");
if (webhookCommand >= 0)
{
    if (!botSettings.Enabled || webhookCommand + 1 == args.Length ||
        !Uri.TryCreate(args[webhookCommand + 1], UriKind.Absolute, out var address) ||
        address.Scheme != Uri.UriSchemeHttps || address.AbsolutePath != "/" ||
        address.Query.Length > 0 || address.Fragment.Length > 0 || address.UserInfo.Length > 0)
    {
        Console.Error.WriteLine("Configure the bot and pass a public HTTPS origin.");
        Environment.ExitCode = 1;
        return;
    }
    await using var scope = app.Services.CreateAsyncScope();
    var telegram = scope.ServiceProvider.GetRequiredService<TelegramService>();
    if (!await telegram.SetWebhookAsync(new Uri(address, "/api/telegramwebhook/webhook")))
    {
        Console.Error.WriteLine("Telegram rejected webhook registration or could not be reached.");
        Environment.ExitCode = 1;
        return;
    }
    Console.WriteLine("Telegram webhook registered.");
    return;
}

if (args.Contains("--migrate") || builder.Configuration.GetValue<bool>("MIGRATE_ON_START"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AtelierContext>().Database.MigrateAsync();
    if (args.Contains("--migrate"))
        return;
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", async (AtelierContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));

app.Run();
