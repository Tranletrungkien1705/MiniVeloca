using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniVeloca.Copilot;
using MiniVeloca.Data;
using MiniVeloca.Services;
using VinaCore.Core;
using VinaCore.Core.Auth;
using VinaCore.Core.Copilot;
using VinaCore.Core.Data;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=miniveloca.db";
var usePostgres = VinaDbUtil.IsPostgreSql(conn);

builder.Services.AddDbContext<VelocaDbContext>(o =>
{
    if (usePostgres)
    {
        o.UseNpgsql(VinaDbUtil.ToNpgsql(conn), npg =>
            npg.MigrationsHistoryTable("__EFMigrationsHistory", VelocaDbContext.PgSchema));
    }
    else
    {
        o.UseSqlite(conn);
    }
});

var tokenService = new VelocaTokenService(builder.Configuration);
builder.Services.AddSingleton(tokenService);
builder.Services.AddScoped<VelocaOperationsService>();
builder.Services.AddScoped<VelocaExportService>();
builder.Services.AddHttpClient();

var ssoAuthority = (Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso.onrender.com").TrimEnd('/');

static string? ExtractBearerOrCookieToken(HttpContext ctx)
{
    var auth = ctx.Request.Headers.Authorization.ToString();
    if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        return auth["Bearer ".Length..].Trim();
    }
    if (ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken) && !string.IsNullOrWhiteSpace(cookieToken))
    {
        return cookieToken.Trim();
    }
    return null;
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "MultiJwt";
    options.DefaultChallengeScheme = "MultiJwt";
})
.AddPolicyScheme("MultiJwt", "Local or MiniSSO JWT", options =>
{
    options.ForwardDefaultSelector = ctx =>
    {
        var token = ExtractBearerOrCookieToken(ctx);
        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
                if (string.Equals(jwt.Issuer, VelocaTokenService.LocalIssuer, StringComparison.Ordinal))
                {
                    return "LocalJwt";
                }
            }
            catch { }
        }
        return "MiniSsoJwt";
    };
})
.AddJwtBearer("LocalJwt", o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = VelocaTokenService.LocalIssuer,
        ValidateAudience = true,
        ValidAudience = "miniveloca",
        ValidateLifetime = true,
        IssuerSigningKey = tokenService.SigningKey,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            ctx.Token ??= ExtractBearerOrCookieToken(ctx.HttpContext);
            return Task.CompletedTask;
        }
    };
})
.AddJwtBearer("MiniSsoJwt", o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https", StringComparison.OrdinalIgnoreCase);
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = ssoAuthority,
        ValidateAudience = false,
        ValidateLifetime = true,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            ctx.Token ??= ExtractBearerOrCookieToken(ctx.HttpContext);
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

builder.Services.AddSingleton<IVinaCopilotTool, SearchBulletinsTool>();
builder.Services.AddSingleton<IVinaCopilotTool, CheckSubscriptionQuotaTool>();
builder.Services.AddSingleton<IVinaCopilotTool, ExportReportTool>();
builder.Services.AddSingleton<IVinaCopilotTool, CreateHandoverMinutesTool>();
builder.Services.AddSingleton<IVinaCopilotTool, CreateBorrowCommitmentTool>();
builder.Services.AddSingleton<IVinaCopilotTool, RunPriceSyncJobTool>();

builder.Services.AddVinaCorePlatform(opts =>
{
    opts.ConnectionString = conn;
    opts.SystemCode = "MiniVeloca";
    opts.Persona = new VinaCopilotPersona(
        BotName: "VelocaCopilot",
        SystemCode: "MiniVeloca",
        RoleTitle: "Trợ lý Điều hành Đại lý, Hợp đồng & Bảo hành",
        WelcomeMessage: "Xin chào! Tôi là VelocaCopilot. Tôi có thể tra cứu bản tin kỹ thuật, kiểm tra quota thuê bao, xuất báo cáo hoặc lập biên bản iDealer (luôn có Thẻ Xác Nhận trước khi ghi DB).",
        SuggestedPrompts:
        [
            "Tra cứu bản tin kỹ thuật ECU",
            "Kiểm tra hạn mức thuê bao Portal",
            "Lập biên bản bàn giao xe cho anh Hùng 0903123456",
            "Lập cam kết mượn xe cho chị Lan",
            "Chạy job cập nhật giá hàng hóa",
            "Xuất báo cáo tổng hợp PDF"
        ],
        SystemInstruction: "Ưu tiên độ chính xác nghiệp vụ ô tô, đại lý 3S, bản tin kỹ thuật VIN, hợp đồng iDealer và thuê bao VelocaPortal.");
    opts.ResolveActor = http =>
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var uid = http.User.FindFirstValue("sub")
                ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? http.User.FindFirstValue("email")
                ?? "veloca-user";
            var email = http.User.FindFirstValue("email") ?? http.User.FindFirstValue(ClaimTypes.Email);
            var fullName = http.User.FindFirstValue("name") ?? http.User.FindFirstValue(ClaimTypes.Name) ?? email;
            var roles = http.User.FindAll("role")
                .Concat(http.User.FindAll(ClaimTypes.Role))
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (roles.Count == 0) roles.Add("Sales");
            return new CopilotActorContext(uid, email, fullName, roles, IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }
        return new CopilotActorContext("guest", null, "Khách truy cập", ["Guest"], IpAddress: http.Connection.RemoteIpAddress?.ToString());
    };
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers();

var app = builder.Build();
app.UseForwardedHeaders();

var seedCoordinator = app.Services.GetRequiredService<VinaSeedCoordinator>();
if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        seedCoordinator.StartBackgroundSeed(async ct =>
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
            await VelocaSeeder.SeedAsync(db, ct);
        }, app.Logger, maxRetries: 4, app.Lifetime.ApplicationStopping);
    });
}
else
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
    await VelocaSeeder.SeedAsync(db);
}

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    app = "MiniVeloca",
    provider = usePostgres ? "postgres" : "sqlite",
    seedState = usePostgres ? seedCoordinator.State.ToString() : "Ready"
})).AllowAnonymous();

app.MapControllers();
app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
    o.ClientId = Environment.GetEnvironmentVariable("SSO_CLIENT_ID") ?? "vinacore-fleet-sso";
    o.LegacyPasswordClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? "service-secret-demo";
    o.EnableLegacyPasswordLoginApi = false;
});
app.UseVinaCorePlatform("/api/v1/consent", "/api/v1/copilot");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
