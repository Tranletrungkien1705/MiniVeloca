using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using MiniVeloca.Services;
using VinaCore.Core.Consent;

namespace MiniVeloca.Controllers;

public sealed record VelocaLoginDto(string? Email, string? Password);

public sealed record VelocaRegisterDto(
    string Email,
    string Password,
    string FullName,
    string? Phone = null,
    string? Role = null,
    string? DealerCode = null,
    bool ConsentProfileAndLogin = false,
    bool ConsentPreferencesAndAiHistory = false,
    string? PolicyVersion = null);

[ApiController]
public sealed class AuthController : ControllerBase
{
    private readonly VelocaDbContext _db;
    private readonly VelocaTokenService _tokens;
    private readonly VinaConsentStore _consentStore;
    private readonly IHttpClientFactory _httpFactory;

    public AuthController(
        VelocaDbContext db,
        VelocaTokenService tokens,
        VinaConsentStore consentStore,
        IHttpClientFactory httpFactory)
    {
        _db = db;
        _tokens = tokens;
        _consentStore = consentStore;
        _httpFactory = httpFactory;
    }

    [HttpGet("/api/auth/session")]
    [AllowAnonymous]
    public async Task<IActionResult> GetSession(CancellationToken ct)
    {
        var authenticated = User.Identity?.IsAuthenticated == true;
        if (!authenticated)
        {
            return Ok(new
            {
                authenticated = false,
                userId = (string?)null,
                name = (string?)null,
                email = (string?)null,
                roles = Array.Empty<string>(),
                consent = new { hasAcceptedTier1 = false, hasAcceptedTier2 = false, policyVersion = VinaConsentPolicy.Default.PolicyVersion }
            });
        }

        var uid = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email);
        var name = User.Identity?.Name ?? User.FindFirstValue("name") ?? email ?? uid;
        var roles = User.FindAll("role")
            .Concat(User.FindAll(ClaimTypes.Role))
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var consent = await _consentStore.GetStatusAsync(uid, email, ct);
        return Ok(new
        {
            authenticated = true,
            userId = uid,
            name,
            email,
            roles,
            consent = new
            {
                hasAcceptedTier1 = consent.HasAcceptedTier1,
                hasAcceptedTier2 = consent.HasAcceptedTier2,
                isRevoked = consent.IsRevoked,
                policyVersion = consent.PolicyVersion
            }
        });
    }

    [HttpGet("/api/whoami")]
    [Authorize]
    public IActionResult WhoAmI()
    {
        return Ok(new
        {
            app = "miniveloca",
            sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier),
            name = User.Identity?.Name ?? User.FindFirstValue("name"),
            email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email),
            roles = User.FindAll("role").Concat(User.FindAll(ClaimTypes.Role)).Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        });
    }

    [HttpPost("/api/auth/register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] VelocaRegisterDto dto, CancellationToken ct)
    {
        if (dto is null)
        {
            return BadRequest(new { error = "INVALID_REQUEST", message = "Dữ liệu đăng ký không hợp lệ." });
        }

        var consentCheck = VinaConsentValidator.ValidateRegistration(
            dto.ConsentProfileAndLogin,
            dto.Email,
            dto.FullName);

        if (!consentCheck.IsValid)
        {
            return BadRequest(new
            {
                error = consentCheck.ErrorCode,
                message = consentCheck.Message
            });
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
        {
            return BadRequest(new { error = "PASSWORD_TOO_SHORT", message = "Mật khẩu phải từ 6 ký tự trở lên." });
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.VelocaUsers.AnyAsync(u => u.Email.ToLower() == email, ct))
        {
            return Conflict(new { error = "EMAIL_EXISTS", message = $"Email '{email}' đã được đăng ký trên hệ thống." });
        }

        var allowedRoles = new[] { "Sales", "DealerManager", "Accountant", "ServiceAdvisor", "CSKH", "Admin" };
        var requestedRole = allowedRoles.FirstOrDefault(r => r.Equals(dto.Role?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Sales";

        var user = new VelocaUser
        {
            Id = $"usr-{Guid.NewGuid().ToString("N")[..10]}",
            Email = email,
            FullName = dto.FullName.Trim(),
            Phone = (dto.Phone ?? string.Empty).Trim(),
            Role = requestedRole,
            PasswordHash = VelocaSeeder.HashPassword(dto.Password),
            DealerCode = string.IsNullOrWhiteSpace(dto.DealerCode) ? "DL-HN01" : dto.DealerCode.Trim(),
            ConsentProfileAndLogin = dto.ConsentProfileAndLogin,
            ConsentPreferencesAndAiHistory = dto.ConsentPreferencesAndAiHistory,
            PolicyVersion = string.IsNullOrWhiteSpace(dto.PolicyVersion) ? VinaConsentPolicy.Default.PolicyVersion : dto.PolicyVersion.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O")
        };

        _db.VelocaUsers.Add(user);
        await _db.SaveChangesAsync(ct);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();
        var consentRecord = await _consentStore.AcceptAsync(
            new AcceptConsentRequest(
                UserId: user.Id,
                Email: user.Email,
                FullName: user.FullName,
                Phone: user.Phone,
                Role: user.Role,
                SystemCode: "MiniVeloca",
                ConsentProfileAndLogin: dto.ConsentProfileAndLogin,
                ConsentPreferencesAndAiHistory: dto.ConsentPreferencesAndAiHistory,
                PolicyVersion: user.PolicyVersion),
            ip,
            ua,
            ct);

        var token = _tokens.IssueToken(user);
        AppendTokenCookie(token, 28800);

        return Ok(new
        {
            access_token = token,
            token_type = "Bearer",
            user = new { user.Id, user.Email, user.FullName, user.Role, user.DealerCode },
            consent = consentRecord
        });
    }

    [HttpPost("/api/auth/login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] VelocaLoginDto dto, CancellationToken ct)
    {
        var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
        var password = dto.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return BadRequest(new { error = "CREDENTIALS_REQUIRED", message = "Vui lòng nhập đầy đủ Email và Mật khẩu." });
        }

        // 1. Check local VelocaUsers directory first
        var localUser = await _db.VelocaUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);
        if (localUser is not null)
        {
            if (!string.Equals(localUser.PasswordHash, VelocaSeeder.HashPassword(password), StringComparison.Ordinal))
            {
                return Unauthorized(new { error = "INVALID_CREDENTIALS", message = "Email hoặc mật khẩu không đúng." });
            }

            // Ensure consent record exists in VinaCoreUserConsents
            var status = await _consentStore.GetStatusAsync(localUser.Id, localUser.Email, ct);
            if (status.LatestRecord is null && localUser.ConsentProfileAndLogin)
            {
                await _consentStore.AcceptAsync(
                    new AcceptConsentRequest(
                        UserId: localUser.Id,
                        Email: localUser.Email,
                        FullName: localUser.FullName,
                        Phone: localUser.Phone,
                        Role: localUser.Role,
                        SystemCode: "MiniVeloca",
                        ConsentProfileAndLogin: true,
                        ConsentPreferencesAndAiHistory: localUser.ConsentPreferencesAndAiHistory,
                        PolicyVersion: localUser.PolicyVersion),
                    HttpContext.Connection.RemoteIpAddress?.ToString(),
                    Request.Headers.UserAgent.ToString(),
                    ct);
            }

            var token = _tokens.IssueToken(localUser);
            AppendTokenCookie(token, 28800);

            return Ok(new
            {
                access_token = token,
                token_type = "Bearer",
                user = new { localUser.Id, localUser.Email, localUser.FullName, localUser.Role, localUser.DealerCode }
            });
        }

        // 2. Fallback to MiniSSO OIDC ROPC if external SSO_AUTHORITY is configured & reachable
        var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso.onrender.com";
        var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? "service-secret-demo";
        try
        {
            var http = _httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = "fleet-service",
                ["client_secret"] = ssoClientSecret,
                ["username"] = email,
                ["password"] = password,
                ["scope"] = "openid profile email roles"
            });

            using var resp = await http.PostAsync($"{ssoAuthority.TrimEnd('/')}/oauth/token", form, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return Unauthorized(new { error = "INVALID_CREDENTIALS", message = "Email hoặc mật khẩu không đúng." });
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var accessToken = doc.RootElement.TryGetProperty("access_token", out var at) ? at.GetString() : null;
            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var ex) && ex.TryGetInt32(out var secs) ? secs : 28800;

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return StatusCode(502, new { error = "SSO_INVALID_RESPONSE", message = "Phản hồi từ máy chủ SSO không hợp lệ." });
            }

            AppendTokenCookie(accessToken, expiresIn);
            return Ok(new { access_token = accessToken, token_type = "Bearer", email });
        }
        catch
        {
            return Unauthorized(new { error = "INVALID_CREDENTIALS", message = "Email hoặc mật khẩu không đúng." });
        }
    }

    [HttpPost("/api/auth/logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("vc_access_token", new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/"
        });
        return Ok(new { ok = true });
    }

    private void AppendTokenCookie(string token, int maxAgeSeconds)
    {
        Response.Cookies.Append("vc_access_token", token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/",
            MaxAge = TimeSpan.FromSeconds(maxAgeSeconds)
        });
    }
}
