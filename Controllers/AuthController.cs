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

    [HttpGet("/api/whoami")]
    [Authorize]
    public IActionResult WhoAmI()
    {
        return Ok(new
        {
            app = "miniveloca",
            sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier),
            name = User.Identity?.Name ?? User.FindFirstValue("name"),
            email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("login"),
            tenant = User.FindFirstValue("tenant") ?? User.FindFirstValue("dealer_code") ?? "VinaCore",
            roles = User.FindAll("role").Concat(User.FindAll(ClaimTypes.Role)).Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        });
    }

    [HttpPost("/api/auth/register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] VelocaRegisterDto dto, CancellationToken ct)
    {
        if (!_tokens.HasKey) return NoSigningKey();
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

        var allowedRoles = new[] { "Sales", "ServiceAdvisor", "CSKH" }; // quản lý và kế toán do quản trị cấp, không tự nhận khi đăng ký
        var requestedRole = allowedRoles.FirstOrDefault(r => r.Equals(dto.Role?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Sales";

        var user = new VelocaUser
        {
            Id = $"usr-{Guid.NewGuid().ToString("N")[..10]}",
            Email = email,
            FullName = dto.FullName.Trim(),
            Phone = (dto.Phone ?? string.Empty).Trim(),
            Role = requestedRole,
            PasswordHash = VelocaSeeder.HashPassword(dto.Password),
            DealerCode = string.Empty, // quản trị gán; mã đại lý người đăng ký tự khai bị bỏ qua
            ConsentProfileAndLogin = dto.ConsentProfileAndLogin,
            ConsentPreferencesAndAiHistory = dto.ConsentPreferencesAndAiHistory,
            PolicyVersion = string.IsNullOrWhiteSpace(dto.PolicyVersion) ? VinaConsentPolicy.Default.PolicyVersion : dto.PolicyVersion.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O")
        };

        _db.VelocaUsers.Add(user);
        await _db.SaveChangesAsync(ct);

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();
        // Email chưa xác minh: đã có đồng thuận của người khác thì không ghi đè, bằng chứng của tài khoản này nằm ở VelocaUsers.
        var consentRecord = (await _consentStore.GetHistoryAsync(null, user.Email, ct)).Count > 0 ? null : await _consentStore.AcceptAsync(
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
            if (!_tokens.HasKey) return NoSigningKey();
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
        var ssoAuthority = (Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com").TrimEnd('/');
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

            using var resp = await http.PostAsync($"{ssoAuthority}/oauth/token", form, ct);
            var code = (int)resp.StatusCode;
            if (code == 429)
            {
                return StatusCode(503, new { error = "SSO_RATE_LIMITED", message = "Máy chủ MiniSSO đang quá tải tạm thời (HTTP 429). Vui lòng thử lại sau 2 giây." });
            }
            if (code >= 500)
            {
                return StatusCode(503, new { error = "SSO_UNAVAILABLE", message = $"Máy chủ MiniSSO đang khởi động (HTTP {code}). Vui lòng thử lại sau vài giây." });
            }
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

    private IActionResult NoSigningKey() => Unauthorized(new { error = "SIGNING_KEY_MISSING", message = "Máy chủ chưa cấu hình khóa phiên nên tài khoản nội bộ chưa dùng được. Hãy đăng nhập bằng MiniSSO." });

    /// <summary>Tài khoản nội bộ và đại lý đang được gán, cho quản trị.</summary>
    [HttpGet("/api/auth/users")]
    [Authorize]
    public async Task<IActionResult> Users(CancellationToken ct) => VelocaAccess.CanManageNetworks(User)
        ? Ok(await _db.VelocaUsers.AsNoTracking().OrderBy(u => u.DealerCode != "").ThenBy(u => u.Email).Select(u => new { u.Id, u.Email, u.FullName, u.Role, u.DealerCode }).ToListAsync(ct))
        : StatusCode(403, new { error = "Chỉ quản trị được xem và gán đại lý cho tài khoản." });

    public sealed record AssignDealerDto(string? DealerCode);

    [HttpPut("/api/auth/users/{id}/dealer")]
    [Authorize]
    public async Task<IActionResult> AssignDealer(string id, [FromBody] AssignDealerDto dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageNetworks(User)) return StatusCode(403, new { error = "Chỉ quản trị được xem và gán đại lý cho tài khoản." });
        var code = (dto.DealerCode ?? string.Empty).Trim();
        if (code.Length > 0 && !await _db.MstDealers.AnyAsync(d => d.DLCode == code, ct)) return BadRequest(new { error = $"Không có đại lý mã {code}." });
        var user = await _db.VelocaUsers.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound(new { error = "Không tìm thấy tài khoản." });
        user.DealerCode = code;
        await _db.SaveChangesAsync(ct);
        return Ok(new { user.Id, user.Email, user.DealerCode });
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
