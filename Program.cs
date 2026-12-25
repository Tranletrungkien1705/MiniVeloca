using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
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

var tokenService = new VelocaTokenService(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(tokenService);
builder.Services.AddScoped<VelocaOperationsService>();
builder.Services.AddScoped<VelocaExportService>();
builder.Services.AddHttpClient();

var ssoAuthority = (Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com").TrimEnd('/');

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
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[MiniVeloca] JWT scheme selector fallback ({ex.GetType().Name})");
            }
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

static bool IsAnonymousPath(PathString path)
{
    if (!path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
    {
        return true; // static files / SPA fallback / health
    }
    return path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/api/v1/consent", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/api/v1/copilot", StringComparison.OrdinalIgnoreCase);
}

var securedPolicy = new AuthorizationPolicyBuilder()
    .RequireAssertion(c =>
        c.User.Identity?.IsAuthenticated == true
        || (c.Resource is HttpContext hc && (
            IsAnonymousPath(hc.Request.Path)
            || hc.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase)
            || hc.Request.Path.Equals("/healthz", StringComparison.OrdinalIgnoreCase))))
    .Build();

builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = securedPolicy;
});

builder.Services.AddCors(o => o.AddPolicy("VelocaCors", p => p
    .SetIsOriginAllowed(origin =>
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var u)) return false;
        // Không app nào gọi chéo sang đây kèm cookie: chỉ nhận đúng host của app; localhost cho máy phát triển.
        if (u.Host == "localhost") return !builder.Environment.IsProduction();
        return u.Scheme == Uri.UriSchemeHttps && u.Host == "miniveloca-yyff.onrender.com";
    })
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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
    // Các POST này chỉ tính và xuất tệp, không ghi dữ liệu.
    opts.ReadOnlyPostPaths = ["/api/v1/export/table.xlsx", "/api/v1/export/table.pdf"];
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

builder.Services.AddControllers(o => { o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(securedPolicy)); o.Filters.Add<VelocaRuleFilter>(); });

var app = builder.Build();
app.UseForwardedHeaders();

var seedCoordinator = app.Services.GetRequiredService<VinaSeedCoordinator>();
if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        seedCoordinator.StartBackgroundSeed(async ct =>
        {
            await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "miniveloca", ct);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
            await VelocaSeeder.SeedAsync(db, app.Configuration, app.Environment.IsProduction(), ct);
        }, app.Logger, maxRetries: 4, app.Lifetime.ApplicationStopping);
    });
}
else
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
    await VelocaSeeder.SeedAsync(db, app.Configuration, app.Environment.IsProduction());
}

app.UseCors("VelocaCors");
app.UseAuthentication();

// X-Api-Key: key = hex(HMAC-SHA256(VELOCA_APIKEY_SECRET, OrgId)); X-Org-Id must match an Active tenant in DB.
app.Use(async (ctx, next) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true
        && ctx.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && ctx.Request.Headers.TryGetValue("X-Api-Key", out var keyValues)
        && ctx.Request.Headers.TryGetValue("X-Org-Id", out var orgValues))
    {
        var secret = Environment.GetEnvironmentVariable("VELOCA_APIKEY_SECRET");
        var key = keyValues.ToString();
        var orgId = orgValues.ToString();
        if (!string.IsNullOrWhiteSpace(secret) && !string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(orgId))
        {
            var expected = Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(secret), System.Text.Encoding.UTF8.GetBytes(orgId)));
            var ok = System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(expected.ToLowerInvariant()),
                System.Text.Encoding.UTF8.GetBytes(key.Trim().ToLowerInvariant()));
            if (ok)
            {
                var db = ctx.RequestServices.GetRequiredService<VelocaDbContext>();
                var tenantOk = await db.NetworkTenants.AsNoTracking()
                    .AnyAsync(t => t.OrgId == orgId && t.Status == "Active", ctx.RequestAborted);
                if (tenantOk)
                {
                    var id = new ClaimsIdentity(
                        [new Claim("sub", "apikey:" + orgId), new Claim("name", "ApiKey " + orgId),
                         new Claim("org_id", orgId), new Claim("role", "ApiClient")],
                        "ApiKey", "name", "role");
                    // Khóa API thuộc một đơn vị: chỉ đọc, và không đọc danh sách khách, hợp đồng của các đại lý khác.
                    if (!HttpMethods.IsGet(ctx.Request.Method)
                        || ctx.Request.Path.StartsWithSegments("/api/idealer") || ctx.Request.Path.StartsWithSegments("/api/export")
                        || ctx.Request.Path.StartsWithSegments("/api/master/customers") || ctx.Request.Path.StartsWithSegments("/api/v1/vin"))
                    {
                        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await ctx.Response.WriteAsJsonAsync(new { error = "Khóa API của đơn vị không có quyền với dữ liệu này." });
                        return;
                    }
                    ctx.User = new ClaimsPrincipal(id);
                }
            }
        }
    }
    await next();
});

app.Use(async (ctx, next) =>
{
    var p = ctx.Request.Path;
    if (p.StartsWithSegments("/api") && !p.StartsWithSegments("/api/auth") && !p.StartsWithSegments("/api/whoami") && !p.StartsWithSegments("/api/v1/consent") && VelocaAccess.IsWaitingForDealer(ctx.User))
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { error = "DEALER_NOT_ASSIGNED", message = "Tài khoản đang chờ quản trị gán đại lý. Gán xong, hãy đăng nhập lại." });
        return;
    }
    await next();
});

app.UseAuthorization();
app.Use(MiniVeloca.Services.AccountGate.InvokeAsync);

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
    o.LegacyPasswordClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? string.Empty;
    o.EnableLegacyPasswordLoginApi = false;
});
app.UseVinaCorePlatform("/api/v1/consent", "/api/v1/copilot");
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

public partial class Program { }
