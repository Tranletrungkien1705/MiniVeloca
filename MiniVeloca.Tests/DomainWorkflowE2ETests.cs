using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MiniVeloca.Tests;

/// <summary>
/// Kiểm thử E2E nghiệp vụ end-to-end cho MiniVeloca:
/// 1) Đại lý -> Chính sách chiết khấu & đồng bộ giá -> Nhập kho VIN/QR -> Hợp đồng iDealer -> Hóa đơn -> Biên bản bàn giao & Xuất Excel/PDF
/// 2) Thuê bao Portal & Duyệt -> Bảo hiểm & Gia hạn -> Yêu cầu bảo hành -> Ticket hỗ trợ -> Biên bản hủy & PDF
/// 3) Cô lập khách (Guest 401) trên toàn bộ route ghi dữ liệu và xuất báo cáo.
/// </summary>
[Collection("VelocaWeb")]
public sealed class DomainWorkflowE2ETests
{
    private static readonly byte[] PkZipHeader = [0x50, 0x4B, 0x03, 0x04];
    private readonly VelocaWebFactory _factory;

    public DomainWorkflowE2ETests(VelocaWebFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateGuestClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email = "admin@veloca.vn")
    {
        var client = CreateGuestClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Veloca@2026" });
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("access_token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task E2E_01_DealerToPriceSyncToInboundContractInvoiceHandoverAndExport()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var dealerCode = $"DL-E2E-{suffix}";
        var customerName = $"Khách E2E {suffix}";
        var vin = $"RLUCN81E2E{suffix}99";

        // 1. Tạo đại lý + khách hàng master
        var dlrResp = await client.PostAsJsonAsync("/api/master/dealers", new
        {
            dlCode = dealerCode,
            dlName = $"Veloca 3S E2E {suffix}",
            provinceName = "Hà Nội",
            dlPhoneNo = "02438889999"
        });
        Assert.Equal(HttpStatusCode.OK, dlrResp.StatusCode);

        var custResp = await client.PostAsJsonAsync("/api/master/customers", new
        {
            customerName,
            phone = "0909112233",
            email = $"kh_{suffix.ToLowerInvariant()}@example.com",
            dealerCode
        });
        Assert.Equal(HttpStatusCode.OK, custResp.StatusCode);

        // 2. Tạo chính sách chiết khấu & chạy Job đồng bộ giá đại lý
        var discResp = await client.PostAsJsonAsync("/api/skycic/discounts", new
        {
            dealerCode,
            dealerName = $"Veloca 3S E2E {suffix}",
            modelCode = "VLC-",
            discountType = "Percent",
            discountRate = 2.5m
        });
        Assert.Equal(HttpStatusCode.OK, discResp.StatusCode);

        var syncResp = await client.PostAsync("/api/skycic/price-sync/run", null);
        Assert.Equal(HttpStatusCode.OK, syncResp.StatusCode);
        using (var syncDoc = JsonDocument.Parse(await syncResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Completed", syncDoc.RootElement.GetProperty("status").GetString());
            Assert.True(syncDoc.RootElement.GetProperty("skusProcessed").GetInt32() > 0);
        }

        // 3. Nhập kho xe kèm VIN / Lot / QR
        var invResp = await client.PostAsJsonAsync("/api/idealer/inventory", new
        {
            invCodeInActual = "KHO-HN01",
            invName = "Kho Tổng Thăng Long",
            productCode = "VLC-IONIQ5",
            productName = "Veloca IONIQ 5 Prestige EV",
            qty = 1,
            unitPriceIn = 1350000000m,
            discountVal = 20000000m,
            productLotNo = $"LOT-{suffix}",
            serialNo = vin
        });
        Assert.Equal(HttpStatusCode.OK, invResp.StatusCode);
        using (var invDoc = JsonDocument.Parse(await invResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1330000000m, invDoc.RootElement.GetProperty("valInAfterDesc").GetDecimal());
            Assert.StartsWith("QR-", invDoc.RootElement.GetProperty("qrCode").GetString());
        }

        // 4. Lập hợp đồng iDealer -> cập nhật trạng thái Signed -> xuất hóa đơn -> Paid
        var ctrResp = await client.PostAsJsonAsync("/api/idealer/contracts", new
        {
            customerName,
            customerPhone = "0909112233",
            dealerCode,
            modelName = "Veloca IONIQ 5 Prestige EV",
            vin,
            totalAfterVat = 1450000000m,
            depositAmount = 150000000m
        });
        Assert.Equal(HttpStatusCode.OK, ctrResp.StatusCode);
        using var ctrDoc = JsonDocument.Parse(await ctrResp.Content.ReadAsStringAsync());
        var ctrId = ctrDoc.RootElement.GetProperty("id").GetString()!;
        var contractNo = ctrDoc.RootElement.GetProperty("contractNo").GetString()!;
        Assert.True(ctrDoc.RootElement.GetProperty("vatAmount").GetDecimal() > 0);

        var signResp = await client.PutAsJsonAsync($"/api/idealer/contracts/{ctrId}", new
        {
            contractName = $"HĐMB Xe Veloca IONIQ 5 {suffix}",
            contractType = "Standard",
            contractDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd"),
            dealerCode,
            customerName,
            customerPhone = "0909112233",
            modelName = "Veloca IONIQ 5 Prestige EV",
            vin,
            depositAmount = 150000000m,
            subTotalBeforeVat = ctrDoc.RootElement.GetProperty("subTotalBeforeVat").GetDecimal(),
            vatAmount = ctrDoc.RootElement.GetProperty("vatAmount").GetDecimal(),
            totalAfterVat = 1450000000m,
            status = "Signed"
        });
        Assert.Equal(HttpStatusCode.OK, signResp.StatusCode);

        var invoiceResp = await client.PostAsJsonAsync("/api/idealer/invoices", new
        {
            customerName,
            contractNo,
            qty = 1,
            totalAmount = 1450000000m,
            status = "Issued"
        });
        Assert.Equal(HttpStatusCode.OK, invoiceResp.StatusCode);
        using var invoiceDoc = JsonDocument.Parse(await invoiceResp.Content.ReadAsStringAsync());
        var invoiceId = invoiceDoc.RootElement.GetProperty("id").GetString()!;

        var settleInvResp = await client.PutAsJsonAsync($"/api/idealer/invoices/{invoiceId}", new
        {
            contractNo,
            customerName,
            qty = 1,
            subTotal = invoiceDoc.RootElement.GetProperty("subTotal").GetDecimal(),
            taxAmount = invoiceDoc.RootElement.GetProperty("taxAmount").GetDecimal(),
            totalAmount = 1450000000m,
            status = "Paid",
            description = "Thanh toán đầy đủ theo hợp đồng E2E"
        });
        Assert.Equal(HttpStatusCode.OK, settleInvResp.StatusCode);
        using (var settledDoc = JsonDocument.Parse(await settleInvResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Paid", settledDoc.RootElement.GetProperty("status").GetString());
        }

        // 5. Biên bản bàn giao xe + PDF + Xuất Excel/PDF hợp đồng & bảng tổng hợp
        var hoResp = await client.PostAsJsonAsync("/api/idealer/handovers", new
        {
            dlrContractNo = contractNo,
            dealerName = $"Veloca 3S E2E {suffix}",
            customerName,
            customerPhoneNo = "0909112233",
            modelName = "Veloca IONIQ 5 Prestige EV",
            vin
        });
        Assert.Equal(HttpStatusCode.OK, hoResp.StatusCode);
        using var hoDoc = JsonDocument.Parse(await hoResp.Content.ReadAsStringAsync());
        var hoId = hoDoc.RootElement.GetProperty("id").GetString()!;

        var hoPdf = await client.GetByteArrayAsync($"/api/idealer/handovers/{hoId}/pdf");
        Assert.True(hoPdf.Length > 1500);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(hoPdf, 0, 5));

        var xlsxBytes = await client.GetByteArrayAsync("/api/export/excel?module=contracts");
        Assert.Equal(PkZipHeader, xlsxBytes.Take(4).ToArray());
        using (var wb = new XLWorkbook(new MemoryStream(xlsxBytes)))
        {
            Assert.True(wb.Worksheets.Count >= 1);
        }

        var pdfBytes = await client.GetByteArrayAsync("/api/export/pdf?module=contracts");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

        var dashResp = await client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
        var dashJson = await dashResp.Content.ReadAsStringAsync();
        Assert.Contains("kpis", dashJson);
    }

    [Fact]
    public async Task E2E_02_PortalSubscription_InsuranceRenew_Guarantee_Ticket_And_Cancellation()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();

        // 1. Tạo thuê bao Portal & duyệt Active/Paid
        var subResp = await client.PostAsJsonAsync("/api/portal/subscriptions", new
        {
            dealerName = $"Veloca E2E {suffix}",
            packageCode = "PKG-DLR-PRO",
            subscriptionType = "Yearly"
        });
        Assert.Equal(HttpStatusCode.OK, subResp.StatusCode);
        using var subDoc = JsonDocument.Parse(await subResp.Content.ReadAsStringAsync());
        var subId = subDoc.RootElement.GetProperty("id").GetString()!;

        var approveResp = await client.PostAsync($"/api/portal/subscriptions/{subId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        using (var appDoc = JsonDocument.Parse(await approveResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal("Active", appDoc.RootElement.GetProperty("orderStatus").GetString());
            Assert.Equal("Paid", appDoc.RootElement.GetProperty("paymentStatus").GetString());
        }

        // 2. Bảo hiểm & gia hạn +1 năm
        var insResp = await client.PostAsJsonAsync("/api/skycic/insurances", new
        {
            plateNo = $"30E-{suffix}",
            vin = $"RLUINS{suffix}001",
            customerName = $"Chủ xe {suffix}",
            insName = "Bảo hiểm Bảo Việt",
            insStartDate = "2025-08-01",
            insEndDate = "2026-08-01",
            premiumAmount = 16200000m
        });
        Assert.Equal(HttpStatusCode.OK, insResp.StatusCode);
        using var insDoc = JsonDocument.Parse(await insResp.Content.ReadAsStringAsync());
        var insId = insDoc.RootElement.GetProperty("id").GetString()!;

        var renewResp = await client.PostAsync($"/api/skycic/insurances/{insId}/renew", null);
        Assert.Equal(HttpStatusCode.OK, renewResp.StatusCode);
        using (var renewDoc = JsonDocument.Parse(await renewResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal("1", renewDoc.RootElement.GetProperty("renewalStatus").GetString());
            Assert.Equal("2027-08-01", renewDoc.RootElement.GetProperty("insEndDate").GetString());
        }

        // 3. Yêu cầu bảo hành & Ticket hỗ trợ
        var claimResp = await client.PostAsJsonAsync("/api/skycic/guarantees", new
        {
            vin = $"RLUINS{suffix}001",
            dealerCode = "DL-HN01",
            customerName = $"Chủ xe {suffix}",
            partCode = "PT-ECU-01",
            claimAmount = 8500000m,
            claimStatus = "Pending"
        });
        Assert.Equal(HttpStatusCode.OK, claimResp.StatusCode);
        using var claimDoc = JsonDocument.Parse(await claimResp.Content.ReadAsStringAsync());
        var claimId = claimDoc.RootElement.GetProperty("id").GetString()!;

        var updClaim = await client.PutAsJsonAsync($"/api/skycic/guarantees/{claimId}", new
        {
            vin = $"RLUINS{suffix}001",
            dealerCode = "DL-HN01",
            customerName = $"Chủ xe {suffix}",
            partCode = "PT-ECU-01",
            claimAmount = 8500000m,
            claimStatus = "Approved"
        });
        Assert.Equal(HttpStatusCode.OK, updClaim.StatusCode);

        var tkResp = await client.PostAsJsonAsync("/api/portal/tickets", new
        {
            ticketName = $"Hỗ trợ E2E {suffix}",
            customerName = $"Chủ xe {suffix}",
            customerPhoneNo = "0908111222"
        });
        Assert.Equal(HttpStatusCode.OK, tkResp.StatusCode);

        // 4. Biên bản hủy hợp đồng + PDF + Table Export
        var cancelResp = await client.PostAsJsonAsync("/api/idealer/cancellations", new
        {
            dealerName = $"Veloca E2E {suffix}",
            customerName = $"Chủ xe {suffix}",
            customerPhoneNo = "0908111222",
            dlrContractNo = $"HDMB-CANCEL-{suffix}",
            modelName = "Veloca Tucson",
            unitPrice = 920000000m,
            depositRefundVal = 50000000m,
            cancelReason = "Đổi phiên bản xe"
        });
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        using var cancelDoc = JsonDocument.Parse(await cancelResp.Content.ReadAsStringAsync());
        var cancelId = cancelDoc.RootElement.GetProperty("id").GetString()!;

        var cancelPdf = await client.GetByteArrayAsync($"/api/idealer/cancellations/{cancelId}/pdf");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(cancelPdf, 0, 5));
    }

    [Fact]
    public async Task E2E_03_GuestRequests_AreRejectedWith401_OnProtectedAndMutatingRoutes()
    {
        using var guest = CreateGuestClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/idealer/contracts", new { customerName = "Guest", modelName = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/master/dealers", new { dlCode = "DL-G", dlName = "Guest" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/portal/subscriptions", new { dealerName = "Guest", packageCode = "PKG-DLR-PRO" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsync("/api/skycic/price-sync/run", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/export/table.xlsx", new { title = "T", columns = new[] { "A" }, rows = Array.Empty<string[]>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/export/excel?module=contracts")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/export/pdf?module=dashboard")).StatusCode);
    }
}
