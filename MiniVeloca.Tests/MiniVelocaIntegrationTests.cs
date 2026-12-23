using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using VinaCore.Core.Copilot;
using Xunit;

namespace MiniVeloca.Tests;

public sealed class VelocaWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"miniveloca_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Secret", Guid.NewGuid().ToString("N"));
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={_dbPath}");
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { }
        }
    }
}

[CollectionDefinition("VelocaWeb")]
public sealed class VelocaWebCollection : ICollectionFixture<VelocaWebFactory> { }

[Collection("VelocaWeb")]
public sealed class MiniVelocaIntegrationTests
{
    private readonly VelocaWebFactory _factory;

    public MiniVelocaIntegrationTests(VelocaWebFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClientWithCleanCookies() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private async Task<string> LoginAsAsync(HttpClient client, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Veloca@2026" });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("access_token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return token;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email = "admin@veloca.vn")
    {
        var client = CreateClientWithCleanCookies();
        await LoginAsAsync(client, email);
        return client;
    }

    [Fact]
    public async Task T01_Healthz_Returns200Immediately_WithReadyState()
    {
        using var client = CreateClientWithCleanCookies();
        var resp = await client.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await resp.Content.ReadAsStringAsync();
        Assert.Contains("MiniVeloca", json);
        Assert.Contains("ok", json);
    }

    [Fact]
    public async Task T02_SpaIndexAndSession_Returns200_Zero401OnLanding()
    {
        using var client = CreateClientWithCleanCookies();
        var indexResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, indexResp.StatusCode);
        var html = await indexResp.Content.ReadAsStringAsync();
        Assert.Contains("MiniVeloca", html);
        Assert.DoesNotContain("<iframe", html, StringComparison.OrdinalIgnoreCase);

        var sessionResp = await client.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, sessionResp.StatusCode);
        using var doc = JsonDocument.Parse(await sessionResp.Content.ReadAsStringAsync());
        Assert.False(doc.RootElement.GetProperty("authenticated").GetBoolean());
    }

    [Fact]
    public async Task T03_Dashboard_AggregatesAllThreeLegacyPillars()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var resp = await client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var kpis = doc.RootElement.GetProperty("kpis");
        Assert.True(kpis.GetProperty("totalContracts").GetInt32() >= 8);
        Assert.True(kpis.GetProperty("activeBulletins").GetInt32() >= 5);
        Assert.True(kpis.GetProperty("activeSubs").GetInt32() >= 4);
        Assert.True(kpis.GetProperty("dealerCount").GetInt32() >= 16);
    }

    [Fact]
    public async Task T04_Skycic_Bulletin_FullCrudLifecycle()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var createResp = await client.PostAsJsonAsync("/api/skycic/bulletins", new
        {
            bulletinNoUser = "TBKT-TEST-99",
            title = "Chiến dịch kiểm tra phần mềm hộp số 8AT",
            bulletinType = "Service",
            dateExpired = "2026-12-31",
            status = "Published"
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        using var createdDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var id = createdDoc.RootElement.GetProperty("id").GetString()!;

        var updResp = await client.PutAsJsonAsync($"/api/skycic/bulletins/{id}", new
        {
            bulletinNoUser = "TBKT-TEST-99-UPD",
            title = "Chiến dịch kiểm tra hộp số 8AT (Cập nhật)",
            bulletinType = "Recall",
            dateExpired = "2026-12-31",
            status = "Closed",
            remark = "Đã hoàn tất",
            fileNameAttachment = "tbkt.pdf"
        });
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);

        var delResp = await client.DeleteAsync($"/api/skycic/bulletins/{id}");
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);
    }

    [Fact]
    public async Task T05_Skycic_Insurance_CreateAndRenewPlusOneYear()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var createResp = await client.PostAsJsonAsync("/api/skycic/insurances", new
        {
            plateNo = "30K-889.99",
            vin = "RLUCN81BDPN999888",
            customerName = "Đỗ Thành Công",
            insName = "Bảo hiểm PVI",
            insStartDate = "2025-07-01",
            insEndDate = "2026-07-01",
            premiumAmount = 14500000m
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        using var doc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var id = doc.RootElement.GetProperty("id").GetString()!;

        var renewResp = await client.PostAsync($"/api/skycic/insurances/{id}/renew", null);
        Assert.Equal(HttpStatusCode.OK, renewResp.StatusCode);
        using var renewedDoc = JsonDocument.Parse(await renewResp.Content.ReadAsStringAsync());
        Assert.Equal("1", renewedDoc.RootElement.GetProperty("renewalStatus").GetString());
        Assert.Equal("ALREADY", renewedDoc.RootElement.GetProperty("contactStatus").GetString());
        Assert.Equal("2027-07-01", renewedDoc.RootElement.GetProperty("insEndDate").GetString());
    }

    [Fact]
    public async Task T06_Skycic_PriceSyncJob_RecomputesDealerPricesAndLogsRun()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var runResp = await client.PostAsync("/api/skycic/price-sync/run", null);
        Assert.Equal(HttpStatusCode.OK, runResp.StatusCode);
        using var doc = JsonDocument.Parse(await runResp.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.GetProperty("skusProcessed").GetInt32() >= 16);
        Assert.Equal("Completed", doc.RootElement.GetProperty("status").GetString());

        var logsResp = await client.GetAsync("/api/skycic/price-sync/logs");
        Assert.Equal(HttpStatusCode.OK, logsResp.StatusCode);
    }

    [Fact]
    public async Task T07_Skycic_ToolGenNetWork_ProvisionsTenantAndStarterSubscription()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var netName = $"Đại lý Veloca Huế {Guid.NewGuid().ToString("N")[..4]}";
        var resp = await client.PostAsJsonAsync("/api/skycic/networks", new
        {
            networkName = netName,
            taxCode = "3301829401",
            provinceCode = "TT-HUE",
            packageCode = "PKG-DLR-PRO",
            adminEmail = "hue@veloca.vn"
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var subsJson = await client.GetStringAsync("/api/portal/subscriptions");
        Assert.Contains(netName, subsJson);
    }

    [Fact]
    public async Task T08_IDealer_Contract_And_Invoice_Crud()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var ctrResp = await client.PostAsJsonAsync("/api/idealer/contracts", new
        {
            customerName = "Phạm Tuấn Kiệt",
            customerPhone = "0908776655",
            dealerCode = "DL-HN01",
            modelName = "Veloca Tucson 2.0 Dầu Đặc Biệt",
            totalAfterVat = 959000000m,
            depositAmount = 100000000m
        });
        Assert.Equal(HttpStatusCode.OK, ctrResp.StatusCode);
        using var ctrDoc = JsonDocument.Parse(await ctrResp.Content.ReadAsStringAsync());
        Assert.True(ctrDoc.RootElement.GetProperty("vatAmount").GetDecimal() > 0);

        var invResp = await client.PostAsJsonAsync("/api/idealer/invoices", new
        {
            customerName = "Phạm Tuấn Kiệt",
            contractNo = ctrDoc.RootElement.GetProperty("contractNo").GetString(),
            totalAmount = 959000000m
        });
        Assert.Equal(HttpStatusCode.OK, invResp.StatusCode);
    }

    [Fact]
    public async Task T09_IDealer_HandoverMinutes_CreateAndExportValidPdf()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var createResp = await client.PostAsJsonAsync("/api/idealer/handovers", new
        {
            dlrContractNo = "HDMB-HN01-2026-001",
            dealerName = "Veloca Thăng Long 3S",
            customerName = "Nguyễn Hoàng Nam",
            customerPhoneNo = "0904556677",
            modelName = "Veloca IONIQ 5 Prestige EV",
            vin = "KMHKN81AFPU771122"
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        using var doc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var id = doc.RootElement.GetProperty("id").GetString()!;

        var pdfResp = await client.GetAsync($"/api/idealer/handovers/{id}/pdf");
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        var bytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 2000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task T10_IDealer_BorrowCommitment_ExportValidPdf()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var list = await client.GetFromJsonAsync<JsonElement>("/api/idealer/borrows");
        var id = list[0].GetProperty("id").GetString()!;
        var pdfBytes = await client.GetByteArrayAsync($"/api/idealer/borrows/{id}/pdf");
        Assert.True(pdfBytes.Length > 2000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }

    [Fact]
    public async Task T11_IDealer_CancellationMinutes_ExportValidPdf()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var list = await client.GetFromJsonAsync<JsonElement>("/api/idealer/cancellations");
        var id = list[0].GetProperty("id").GetString()!;
        var pdfBytes = await client.GetByteArrayAsync($"/api/idealer/cancellations/{id}/pdf");
        Assert.True(pdfBytes.Length > 2000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }

    [Fact]
    public async Task T12_IDealer_WarehouseInbound_QR_Lot_Serial_Crud()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var resp = await client.PostAsJsonAsync("/api/idealer/inventory", new
        {
            invCodeInActual = "KHO-HN01",
            invName = "Kho Tổng Thăng Long",
            productCode = "VLC-STF-HEV",
            productName = "Veloca SantaFe Hybrid",
            qty = 2,
            unitPriceIn = 1268000000m,
            discountVal = 10000000m,
            productLotNo = "LOT-TEST-01",
            serialNo = "RLUSN81HEPN888999"
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        Assert.Equal(2526000000m, doc.RootElement.GetProperty("valInAfterDesc").GetDecimal());
        Assert.StartsWith("QR-", doc.RootElement.GetProperty("qrCode").GetString());
    }

    [Fact]
    public async Task T13_Portal_Subscriptions_Campaigns_And_ETickets_Lifecycle()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var subResp = await client.PostAsJsonAsync("/api/portal/subscriptions", new
        {
            dealerName = "Veloca Quảng Ngãi 3S",
            packageCode = "PKG-DLR-PRO",
            subscriptionType = "Yearly"
        });
        Assert.Equal(HttpStatusCode.OK, subResp.StatusCode);
        using var subDoc = JsonDocument.Parse(await subResp.Content.ReadAsStringAsync());
        var subId = subDoc.RootElement.GetProperty("id").GetString()!;

        var appResp = await client.PostAsync($"/api/portal/subscriptions/{subId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, appResp.StatusCode);
        using var appDoc = JsonDocument.Parse(await appResp.Content.ReadAsStringAsync());
        Assert.Equal("Active", appDoc.RootElement.GetProperty("orderStatus").GetString());

        var tkResp = await client.PostAsJsonAsync("/api/portal/tickets", new
        {
            ticketName = "Hỗ trợ đồng bộ VIN mới",
            customerName = "Nguyễn Hoàng",
            customerPhoneNo = "0912345678"
        });
        Assert.Equal(HttpStatusCode.OK, tkResp.StatusCode);
    }

    [Fact]
    public async Task T14_Master_Dealers_Customers_Catalogs_And_Columns_Crud()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var banks = await client.GetFromJsonAsync<JsonElement>("/api/master/catalogs?type=Bank");
        Assert.True(banks.GetArrayLength() >= 5);

        var cols = await client.GetFromJsonAsync<JsonElement>("/api/master/columns");
        Assert.True(cols.GetArrayLength() >= 15);

        var dlrResp = await client.PostAsJsonAsync("/api/master/dealers", new
        {
            dlCode = $"DL-T-{Random.Shared.Next(100, 999)}",
            dlName = "Veloca Ninh Bình 3S",
            provinceName = "Ninh Bình",
            dlPhoneNo = "02293881122"
        });
        Assert.Equal(HttpStatusCode.OK, dlrResp.StatusCode);
    }

    [Fact]
    public async Task T15_Exports_AllModules_ReturnValidExcelPkAndPdfMagicBytes()
    {
        using var client = await CreateAuthenticatedClientAsync();
        foreach (var mod in new[]
        {
            "dashboard", "bulletins", "contracts", "inventory", "tickets", "dealers",
            "price-sync", "networks", "packages", "calls", "emails"
        })
        {
            var xlsxBytes = await client.GetByteArrayAsync($"/api/export/excel?module={mod}");
            Assert.True(xlsxBytes.Length > 1500);
            Assert.Equal((byte)'P', xlsxBytes[0]);
            Assert.Equal((byte)'K', xlsxBytes[1]);
            using (var ms = new MemoryStream(xlsxBytes))
            using (var wb = new XLWorkbook(ms))
            {
                Assert.True(wb.Worksheets.Count >= 1);
            }

            var pdfBytes = await client.GetByteArrayAsync($"/api/export/pdf?module={mod}");
            Assert.True(pdfBytes.Length > 1500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }

        // Verify per-screen dynamic table export (Vietnamese title/columns)
        var tableReq = new
        {
            title = "Báo cáo Kiểm định Phân hệ Đại lý",
            subtitle = "Xuất trực tiếp theo màn hình đang mở",
            fileName = "miniveloca-dai-ly",
            columns = new[] { "Mã ĐL", "Tên Đại lý", "Tỉnh/TP", "Trạng thái" },
            rows = new[]
            {
                new[] { "DL-HN01", "Veloca Thăng Long 3S", "Hà Nội", "Hoạt động" }
            }
        };

        var tblXlsxResp = await client.PostAsJsonAsync("/api/export/table.xlsx", tableReq);
        Assert.Equal(HttpStatusCode.OK, tblXlsxResp.StatusCode);
        var tblXlsx = await tblXlsxResp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', tblXlsx[0]);
        Assert.Equal((byte)'K', tblXlsx[1]);

        var tblPdfResp = await client.PostAsJsonAsync("/api/export/table.pdf", tableReq);
        Assert.Equal(HttpStatusCode.OK, tblPdfResp.StatusCode);
        var tblPdf = await tblPdfResp.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(tblPdf, 0, 5));
    }

    [Fact]
    public async Task T16_Consent_Register_Enforces400WhenTier1Unchecked_AndAcceptsWhenChecked()
    {
        using var client = CreateClientWithCleanCookies();

        // Missing Tier-1 consent MUST return HTTP 400
        var badResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "noconsent@veloca.vn",
            password = "Password123",
            fullName = "Lê Minh",
            consentProfileAndLogin = false,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
        var badBody = await badResp.Content.ReadAsStringAsync();
        Assert.Contains("CONSENT_TIER1_REQUIRED", badBody);

        // With Tier-1 checked -> succeeds & authenticates
        var uniqueEmail = $"sales_{Guid.NewGuid().ToString("N")[..6]}@veloca.vn";
        var okResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = uniqueEmail,
            password = "Password123",
            fullName = "Nguyễn Bảo Ngọc",
            phone = "0905123456",
            role = "Sales",
            consentProfileAndLogin = true,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);

        using var regDoc = JsonDocument.Parse(await okResp.Content.ReadAsStringAsync());
        var token = regDoc.RootElement.GetProperty("access_token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var whoamiResp = await client.GetAsync("/api/whoami");
        Assert.Equal(HttpStatusCode.OK, whoamiResp.StatusCode);
        var whoamiJson = await whoamiResp.Content.ReadAsStringAsync();
        Assert.Contains(uniqueEmail, whoamiJson);
    }

    [Fact]
    public async Task T17_Copilot_EnforcesRbac_GuestBlockedOnMutating_SalesBlockedOnPriceSync()
    {
        using var guestClient = CreateClientWithCleanCookies();

        // Unauthenticated Guest is rejected with 401 Unauthorized by VinaCopilot auth-guard
        var guestRead = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu bản tin kỹ thuật ECU" });
        Assert.Equal(HttpStatusCode.Unauthorized, guestRead.StatusCode);

        var guestBlock = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Lập biên bản bàn giao xe cho anh Hùng 0903123456" });
        Assert.Equal(HttpStatusCode.Unauthorized, guestBlock.StatusCode);

        // Authenticated Sales CAN execute ReadOnly tool, CANNOT execute Admin/Accountant Price Sync tool -> 403 BlockedByRbac
        using var salesClient = CreateClientWithCleanCookies();
        await LoginAsAsync(salesClient, "sales@veloca.vn");

        var readResp = await salesClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu bản tin kỹ thuật ECU" });
        Assert.Equal(HttpStatusCode.OK, readResp.StatusCode);
        using var readDoc = JsonDocument.Parse(await readResp.Content.ReadAsStringAsync());
        Assert.Equal("search_bulletins", readDoc.RootElement.GetProperty("toolExecuted").GetString());

        var salesBlock = await salesClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Chạy job cập nhật giá hàng hóa" });
        Assert.Equal(HttpStatusCode.Forbidden, salesBlock.StatusCode);
        using var blockDoc = JsonDocument.Parse(await salesBlock.Content.ReadAsStringAsync());
        Assert.True(blockDoc.RootElement.GetProperty("blockedByRbac").GetBoolean());
    }

    [Fact]
    public async Task T18_Copilot_ConfirmBeforeWrite_StagesPendingAction_AndExecutesOnlyOnOwnerConfirm()
    {
        using var salesClient = CreateClientWithCleanCookies();
        await LoginAsAsync(salesClient, "sales@veloca.vn");

        var uniqueCust = $"Anh Khánh {Guid.NewGuid().ToString("N")[..4]}";
        var draftResp = await salesClient.PostAsJsonAsync("/api/v1/copilot/chat", new
        {
            message = $"Lập biên bản bàn giao xe cho anh {uniqueCust} 0903888999"
        });
        Assert.Equal(HttpStatusCode.OK, draftResp.StatusCode);
        using var draftDoc = JsonDocument.Parse(await draftResp.Content.ReadAsStringAsync());
        var pending = draftDoc.RootElement.GetProperty("pendingAction");
        var actionId = pending.GetProperty("actionId").GetString()!;

        // Before confirmation: NOT in DB yet!
        var beforeList = await salesClient.GetStringAsync("/api/idealer/handovers");
        Assert.DoesNotContain(uniqueCust, beforeList);

        // Different user CANNOT confirm someone else's PendingAction
        using var adminClient = CreateClientWithCleanCookies();
        await LoginAsAsync(adminClient, "admin@veloca.vn");
        var hijackResp = await adminClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
        Assert.Equal(HttpStatusCode.Forbidden, hijackResp.StatusCode);

        // Owner confirms -> executes once & writes HandoverMinutes to DB!
        var confirmResp = await salesClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
        Assert.Equal(HttpStatusCode.OK, confirmResp.StatusCode);
        using var confDoc = JsonDocument.Parse(await confirmResp.Content.ReadAsStringAsync());
        Assert.Equal("create_handover_minutes", confDoc.RootElement.GetProperty("toolExecuted").GetString());
        var entityCode = confDoc.RootElement.GetProperty("entityCode").GetString()!;
        Assert.StartsWith("BBBG-", entityCode);

        var afterList = await salesClient.GetStringAsync("/api/idealer/handovers");
        Assert.Contains(entityCode, afterList);

        // Audit log recorded ConfirmedAndExecuted
        var auditJson = await adminClient.GetStringAsync("/api/v1/copilot/audit");
        Assert.Contains("ConfirmedAndExecuted", auditJson);
    }

    [Fact]
    public async Task T19_SsoEndpoints_ExposeMetadata_RedirectToAuthorize_AndClearSessionOnLogout()
    {
        using var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var ssoLoginResp = await noRedirectClient.GetAsync("/api/auth/sso/login?returnTo=/contracts");
        Assert.Equal(HttpStatusCode.Redirect, ssoLoginResp.StatusCode);
        var location = ssoLoginResp.Headers.Location?.ToString() ?? string.Empty;
        Assert.Contains("/edge/sso/check", location);
        Assert.Contains("returnTo=%2Fcontracts", location);

        var signInResp = await noRedirectClient.GetAsync("/sso-signin?checked=1&returnTo=/contracts");
        Assert.Equal(HttpStatusCode.OK, signInResp.StatusCode);
        Assert.Equal("text/html", signInResp.Content.Headers.ContentType?.MediaType);
        var signInHtml = await signInResp.Content.ReadAsStringAsync();
        Assert.Contains("VinaCore Cloud SSO", signInHtml);
        Assert.Contains("/api/auth/sso/direct-login", signInHtml);
        Assert.Contains("\"/contracts\"", signInHtml);

        using var client = CreateClientWithCleanCookies();
        var anonSession = await client.GetFromJsonAsync<JsonElement>("/api/auth/session");
        Assert.False(anonSession.GetProperty("authenticated").GetBoolean());
        Assert.Equal("/sso-signin", anonSession.GetProperty("ssoLoginUrl").GetString());
        Assert.False(string.IsNullOrWhiteSpace(anonSession.GetProperty("ssoRegisterUrl").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(anonSession.GetProperty("ssoPortalUrl").GetString()));

        await LoginAsAsync(client, "admin@veloca.vn");
        var authSession = await client.GetFromJsonAsync<JsonElement>("/api/auth/session");
        Assert.True(authSession.GetProperty("authenticated").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(authSession.GetProperty("tenant").GetString()));

        var logoutResp = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);
        var logoutJson = await logoutResp.Content.ReadAsStringAsync();
        Assert.Contains("ssoLogoutUrl", logoutJson);
    }
}
