using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MiniVeloca.Tests;

/// <summary>Quyền cấp đơn vị, khóa API theo đơn vị, và các luật tiền của chứng từ.</summary>
[Collection("VelocaWeb")]
public sealed class VelocaRuleTests(VelocaWebFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Veloca@2026" });
        resp.EnsureSuccessStatusCode();
        var token = (await resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static string Tag() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    [Theory]
    [InlineData("https://miniveloca-yyff.onrender.com", true)]
    [InlineData("https://ke-la.onrender.com", false)]
    [InlineData("http://miniveloca-yyff.onrender.com", false)]
    public async Task Cors_ChiNhanHostCuaApp(string origin, bool allowed)
    {
        using var client = factory.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Get, "/healthz");
        req.Headers.Add("Origin", origin);
        using var res = await client.SendAsync(req);
        Assert.Equal(allowed, res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Sales_CannotProvisionAnotherOrganisation_AdminCanOnlyOncePerOrg()
    {
        var org = "ORG-" + Tag();
        using var sales = await As("sales@veloca.vn");
        Assert.Equal(HttpStatusCode.Forbidden, (await sales.PostAsJsonAsync("/api/skycic/networks", new { networkName = "X", orgId = org })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sales.PostAsJsonAsync("/api/portal/subscriptions", new { dealerName = "X", packageCode = "PKG-DLR-PRO", orgId = org })).StatusCode);
        using var admin = await As("admin@veloca.vn");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/skycic/networks", new { networkName = "X", orgId = org })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/skycic/networks", new { networkName = "Y", orgId = org })).StatusCode);
    }

    [Fact]
    public async Task ApiKeyOfOneOrg_ReadsOnlyItsOwnSubscriptions_AndCannotWriteOrReadCustomers()
    {
        var org = "ORG-" + Tag();
        using (var admin = await As("admin@veloca.vn")) (await admin.PostAsJsonAsync("/api/skycic/networks", new { networkName = "Khóa", orgId = org })).EnsureSuccessStatusCode();
        Environment.SetEnvironmentVariable("VELOCA_APIKEY_SECRET", "test-secret");
        try
        {
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Org-Id", org);
            client.DefaultRequestHeaders.Add("X-Api-Key", Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("test-secret"), Encoding.UTF8.GetBytes(org))));
            var mine = await client.GetFromJsonAsync<JsonElement>("/api/portal/subscriptions");
            Assert.All(mine.EnumerateArray(), s => Assert.Equal(org, s.GetProperty("orgId").GetString()));
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/master/customers")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/portal/tickets", new { ticketName = "x" })).StatusCode);
        }
        finally { Environment.SetEnvironmentVariable("VELOCA_APIKEY_SECRET", null); }
    }

    [Fact]
    public async Task SelfRegistration_CannotClaimManagerRole()
    {
        using var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"ql_{Tag().ToLowerInvariant()}@example.com", password = "MatKhau@2026", fullName = "Tự nhận", phone = "0909000111", role = "DealerManager",
            consentProfileAndLogin = true, consentPreferencesAndAiHistory = true, policyVersion = VinaCore.Core.Consent.VinaConsentPolicy.Default.PolicyVersion
        });
        resp.EnsureSuccessStatusCode();
        Assert.Equal("Sales", (await resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("user").GetProperty("role").GetString());
    }

    [Theory]
    [InlineData("User", false)]
    [InlineData("Dealer", false)]
    [InlineData("service", false)]
    [InlineData("DealerManager", false)]
    [InlineData("Admin", true)]
    [InlineData("SuperAdmin", true)]
    public void ChiVaiQuanTri_DuocCapDonVi(string role, bool allowed) =>
        Assert.Equal(allowed, Services.VelocaAccess.CanManageNetworks(new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new("role", role)], "Test", "name", "role"))));

    [Theory]
    [InlineData("Dealer", false)]
    [InlineData("service", false)]
    [InlineData("Warehouse", false)]
    [InlineData("VaiLa", false)]
    [InlineData("Accountant", true)]
    [InlineData("DealerManager", true)]
    [InlineData("Manager", true)]
    [InlineData("SuperAdmin", true)]
    public async Task ChiVaiDuocPhep_SuaVaDuyetThueBao(string role, bool allowed)
    {
        using var client = factory.CreateClient();
        var token = factory.Services.GetRequiredService<Services.VelocaTokenService>().IssueToken(new Models.VelocaUser { Id = "usr-" + Tag(), Email = "vai@example.com", FullName = "Thử vai", Role = role, DealerCode = "DL-THU" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        // Mã không có thật: qua được cửa quyền thì 404, không qua thì 403.
        var wanted = allowed ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden;
        Assert.Equal(wanted, (await client.PostAsync("/api/portal/subscriptions/khong-co/approve", null)).StatusCode);
        Assert.Equal(wanted, (await client.PutAsJsonAsync("/api/portal/subscriptions/khong-co", new { dealerName = "X", packageCode = "PKG" })).StatusCode);
        Assert.Equal(wanted, (await client.DeleteAsync("/api/portal/subscriptions/khong-co")).StatusCode);
        if (allowed) return;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/portal/subscriptions", new { dealerName = "X", packageCode = "PKG" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/portal/packages", new { packageCode = "PKG-" + Tag(), packageName = "X" })).StatusCode);
    }

    [Fact]
    public async Task SelfRegistration_AsAdminOrUser_StaysSales_AfterLogin_AndNoHashInAnyAnswer()
    {
        using var client = factory.CreateClient();
        foreach (var role in new[] { "Admin", "User" })
        {
            var email = $"tu_{Tag().ToLowerInvariant()}@example.com"; var said = "";
            client.DefaultRequestHeaders.Authorization = null;
            var reg = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "MatKhau@2026", fullName = "Tự nhận", phone = "0909000333", role, consentProfileAndLogin = true, consentPreferencesAndAiHistory = true, policyVersion = VinaCore.Core.Consent.VinaConsentPolicy.Default.PolicyVersion });
            reg.EnsureSuccessStatusCode(); said += await reg.Content.ReadAsStringAsync();
            var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "MatKhau@2026" });
            login.EnsureSuccessStatusCode(); said += await login.Content.ReadAsStringAsync();
            var body = await login.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Sales", body.GetProperty("user").GetProperty("role").GetString());
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("access_token").GetString());
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/auth/users")).StatusCode);
            foreach (var url in new[] { "/api/whoami", "/api/v1/consent/me", "/api/v1/consent/export" }) said += await (await client.GetAsync(url)).Content.ReadAsStringAsync();
            Assert.DoesNotContain("passwordHash", said, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Data.VelocaSeeder.HashPassword("MatKhau@2026"), said, StringComparison.OrdinalIgnoreCase);
        }
        using var admin = await As("admin@veloca.vn");
        Assert.DoesNotContain("passwordHash", await admin.GetStringAsync("/api/auth/users"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SelfRegistration_SeesNothing_UntilAdminAssignsDealer()
    {
        var email = $"cho_{Tag().ToLowerInvariant()}@example.com";
        using var client = factory.CreateClient();
        async Task Login(HttpResponseMessage resp)
        {
            resp.EnsureSuccessStatusCode();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString());
        }
        await Login(await client.PostAsJsonAsync("/api/auth/register", new
        {
            email, password = "MatKhau@2026", fullName = "Chờ gán", phone = "0909000222", dealerCode = "DL-HN01",
            consentProfileAndLogin = true, consentPreferencesAndAiHistory = true, policyVersion = VinaCore.Core.Consent.VinaConsentPolicy.Default.PolicyVersion
        }));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/whoami")).StatusCode);
        foreach (var url in new[] { "/api/master/customers", "/api/idealer/contracts", "/api/master/dealers", "/API/idealer/contracts" })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/auth/users")).StatusCode);

        using var admin = await As("admin@veloca.vn");
        var id = (await admin.GetFromJsonAsync<JsonElement>("/api/auth/users")).EnumerateArray().Single(u => u.GetProperty("email").GetString() == email).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/auth/users/{id}/dealer", new { dealerCode = "DL-HN01" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/auth/users/{id}/dealer", new { dealerCode = "KHONG-CO" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/auth/users/{id}/dealer", new { dealerCode = "DL-HN01" })).StatusCode);
        await Login(await client.PostAsJsonAsync("/api/auth/login", new { email, password = "MatKhau@2026" }));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/master/customers")).StatusCode);
    }

    [Fact]
    public async Task RegisteringSomeoneElsesEmail_DoesNotOpenTheirConsent()
    {
        var email = $"nan_{Tag().ToLowerInvariant()}@example.com";
        object Form(string name, string phone) => new { email, fullName = name, phone, password = "MatKhau@2026", systemCode = "MiniVeloca", consentProfileAndLogin = true, consentPreferencesAndAiHistory = true, policyVersion = VinaCore.Core.Consent.VinaConsentPolicy.Default.PolicyVersion };
        using var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/consent/accept", Form("Chủ Thật", "0911222333"))).EnsureSuccessStatusCode();
        var reg = await client.PostAsJsonAsync("/api/auth/register", Form("Kẻ Mạo Danh", "0999888777"));
        reg.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await reg.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString());
        foreach (var url in new[] { "/api/v1/consent/me", "/api/v1/consent/export", $"/api/v1/consent/me?email={email}" })
            Assert.DoesNotContain("0911222333", await (await client.GetAsync(url)).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task WithoutSigningKey_AppStarts_ButLocalSessionsAreRefused()
    {
        using var bare = factory.WithWebHostBuilder(b => b.UseSetting("Jwt:Secret", ""));
        using var client = bare.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/healthz")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { email = "admin@veloca.vn", password = "Veloca@2026" })).StatusCode);
        // Phiên ký bằng khóa từng nằm sẵn trong mã nguồn công khai không được nhận.
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(Encoding.UTF8.GetBytes("MiniVeloca_2026_Enterprise_Local_Fallback_Key_32Bytes!"));
        var forged = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken("miniveloca-local", "miniveloca", [new("sub", "usr-admin"), new("role", "Admin"), new("dealer_code", "DL-HN01")], DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1),
            new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(forged));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/master/customers")).StatusCode);
    }

    [Fact]
    public async Task ContractMoneyRules_HoldFromContractToCancellation()
    {
        var tag = Tag(); var vin = "VIN" + tag; var no = "HD-" + tag;
        using var client = await As("admin@veloca.vn");
        object Contract(string number, decimal deposit = 100) => new { customerName = "A", modelName = "Tucson", contractNo = number, vin, totalAfterVat = 1000m, depositAmount = deposit };
        async Task<HttpStatusCode> Post(string url, object body) => (await client.PostAsJsonAsync("/api/idealer/" + url, body)).StatusCode;

        Assert.Equal(HttpStatusCode.BadRequest, await Post("contracts", Contract(no, 5000)));
        Assert.Equal(HttpStatusCode.OK, await Post("contracts", Contract(no)));
        Assert.Equal(HttpStatusCode.BadRequest, await Post("contracts", Contract(no + "B")));
        Assert.Equal(HttpStatusCode.OK, await Post("invoices", new { customerName = "A", contractNo = no, totalAmount = 800m }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post("invoices", new { customerName = "A", contractNo = no, totalAmount = 800m }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post("cancellations", new { customerName = "A", dlrContractNo = no, totalPmtVal = 100m, depositRefundVal = 900m }));
        Assert.Equal(HttpStatusCode.OK, await Post("cancellations", new { customerName = "A", dlrContractNo = no, totalPmtVal = 100m, depositRefundVal = 100m }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post("cancellations", new { customerName = "A", dlrContractNo = no, totalPmtVal = 100m, depositRefundVal = 100m }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post("handovers", new { customerName = "A", modelName = "Tucson", dlrContractNo = no, vin }));
        var saved = (await client.GetFromJsonAsync<JsonElement>("/api/idealer/contracts")).EnumerateArray().Single(c => c.GetProperty("contractNo").GetString() == no);
        Assert.Equal("Cancelled", saved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task InsuranceRenew_SecondClick_DoesNotAddAnotherYear()
    {
        using var client = await As("admin@veloca.vn");
        var made = await (await client.PostAsJsonAsync("/api/skycic/insurances", new { plateNo = "30A-" + Tag(), insStartDate = DateTime.Today.AddDays(-360).ToString("yyyy-MM-dd"), insEndDate = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd") })).Content.ReadFromJsonAsync<JsonElement>();
        var url = $"/api/skycic/insurances/{made.GetProperty("id").GetString()}/renew";
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(url, null)).StatusCode);
    }

    [Fact]
    public async Task EmailBatch_IsNotReportedAsSent_WithoutMailGateway()
    {
        using var client = await As("admin@veloca.vn");
        var made = await (await client.PostAsJsonAsync("/api/portal/emails", new { subject = "Thử " + Tag(), recipientCount = 150, status = "Sent", sentCount = 150 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pending", made.GetProperty("status").GetString());
        Assert.Equal(0, made.GetProperty("sentCount").GetInt32());
    }

    [Fact]
    public async Task SeedTwice_KeepsExistingAccounts_AndProductionHasNoSampleAccounts()
    {
        async Task Run(bool production, Dictionary<string, string?> settings, Func<Data.VelocaDbContext, Func<Task>, Task> body)
        {
            var path = Path.Combine(Path.GetTempPath(), $"miniveloca_seed_{Guid.NewGuid():N}.db");
            var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<Data.VelocaDbContext>();
            Microsoft.EntityFrameworkCore.SqliteDbContextOptionsBuilderExtensions.UseSqlite(options, $"Data Source={path}");
            var config = Microsoft.Extensions.Configuration.MemoryConfigurationBuilderExtensions.AddInMemoryCollection(new Microsoft.Extensions.Configuration.ConfigurationBuilder(), settings).Build();
            await using (var db = new Data.VelocaDbContext(options.Options))
            {
                Task Boot() => Data.VelocaSeeder.SeedAsync(db, config, production);
                await Boot();
                await body(db, Boot);
            }
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(path);
        }

        await Run(true, [], (db, _) => { Assert.Empty(db.VelocaUsers.ToList()); return Task.CompletedTask; });
        await Run(true, new() { ["VELOCA_ADMIN_EMAIL"] = "qt@example.com", ["VELOCA_ADMIN_PASSWORD"] = "Rieng-" + Tag() }, async (db, boot) =>
        {
            var admin = Assert.Single(db.VelocaUsers.ToList());
            admin.PasswordHash = "DA-DOI"; admin.Role = "Sales";
            await db.SaveChangesAsync();
            await boot();
            db.ChangeTracker.Clear();
            var again = Assert.Single(db.VelocaUsers.ToList());
            Assert.Equal(("DA-DOI", "Sales"), (again.PasswordHash, again.Role));
        });
        await Run(false, [], async (db, boot) =>
        {
            foreach (var u in db.VelocaUsers) { u.PasswordHash = "DA-DOI"; u.Role = "Sales"; }
            await db.SaveChangesAsync();
            var count = db.VelocaUsers.Count();
            await boot();
            db.ChangeTracker.Clear();
            Assert.Equal(count, db.VelocaUsers.Count(u => u.PasswordHash == "DA-DOI" && u.Role == "Sales"));
        });
    }
}
