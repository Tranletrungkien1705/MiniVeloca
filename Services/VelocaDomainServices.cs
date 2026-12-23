using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniVeloca.Data;
using MiniVeloca.Models;

namespace MiniVeloca.Services;

public sealed class VelocaTokenService
{
    public const string LocalIssuer = "miniveloca-local";
    private readonly SymmetricSecurityKey _signingKey;

    public VelocaTokenService(IConfiguration config, IHostEnvironment env)
    {
        var secret = Environment.GetEnvironmentVariable("JWT_SIGNING_SECRET");
        if (string.IsNullOrWhiteSpace(secret)) secret = config["Jwt:Secret"];
        HasKey = !string.IsNullOrWhiteSpace(secret) || env.IsDevelopment();
        if (!HasKey) Console.Error.WriteLine("[MiniVeloca] THIẾU BIẾN JWT_SIGNING_SECRET: tài khoản nội bộ không đăng nhập được, mọi phiên nội bộ bị từ chối (401). Đăng nhập MiniSSO không bị ảnh hưởng.");
        // Không có khóa cấu hình thì dùng khóa ngẫu nhiên của lần chạy này: repo công khai nên không để khóa viết sẵn.
        _signingKey = new SymmetricSecurityKey(string.IsNullOrWhiteSpace(secret) ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(secret.PadRight(32, '_')));
    }

    /// <summary>Có khóa ký phiên nội bộ hay không. Không có thì không phát và không nhận phiên nội bộ.</summary>
    public bool HasKey { get; }

    public SymmetricSecurityKey SigningKey => _signingKey;

    public string IssueToken(VelocaUser user, TimeSpan? lifetime = null)
    {
        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new("sub", user.Id),
            new("sid", Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new("name", user.FullName),
            new(ClaimTypes.Name, user.FullName),
            new("role", user.Role),
            new(ClaimTypes.Role, user.Role),
            new("dealer_code", user.DealerCode),
            new("tenant", user.DealerCode),
            new("login", user.Email)
        };
        // Email người tự đăng ký chưa ai xác minh, mà đồng thuận tra theo email trong phiên: chỉ ghi email sau khi quản trị đã gán đại lý.
        if (!string.IsNullOrWhiteSpace(user.DealerCode)) claims.AddRange([new("email", user.Email), new(ClaimTypes.Email, user.Email)]);

        var token = new JwtSecurityToken(
            issuer: LocalIssuer,
            audience: "miniveloca",
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromHours(8)),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class VelocaOperationsService
{
    private readonly VelocaDbContext _db;

    public VelocaOperationsService(VelocaDbContext db)
    {
        _db = db;
    }

    public async Task<PriceSyncJobRun> RunPriceSyncJobAsync(string triggeredBy, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var prices = await _db.MstPrdPrices.Where(p => p.FlagActive == "1").ToListAsync(ct);
        var discounts = await _db.DealerDiscounts.AsNoTracking().Where(d => d.FlagActive == "1").ToListAsync(ct);
        var today = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        discounts = discounts.Where(d => (string.IsNullOrWhiteSpace(d.EffDateStart) || string.CompareOrdinal(d.EffDateStart, today) <= 0) && (string.IsNullOrWhiteSpace(d.EffDateEnd) || string.CompareOrdinal(d.EffDateEnd, today) >= 0)).ToList();
        var nowIso = DateTimeOffset.UtcNow.ToString("O");
        var updatedCount = 0;

        foreach (var pr in prices)
        {
            var matchedDiscount = discounts.FirstOrDefault(d =>
                pr.ProductCode.StartsWith(d.ModelCode, StringComparison.OrdinalIgnoreCase));

            if (matchedDiscount is not null)
            {
                var targetDealerPrice = matchedDiscount.DiscountType == "Percent"
                    ? Math.Round(pr.RetailPrice * (1m - (matchedDiscount.DiscountRate + 6.0m) / 100m), 0)
                    : Math.Max(0m, pr.RetailPrice - matchedDiscount.DiscountAmount - 35_000_000m);

                if (targetDealerPrice > 0 && targetDealerPrice != pr.DealerPrice)
                {
                    pr.DealerPrice = targetDealerPrice;
                    updatedCount++;
                }
            }
            pr.LastSyncAtUtc = nowIso;
        }

        sw.Stop();
        var run = new PriceSyncJobRun
        {
            JobCode = $"JOB-GIA-{DateTime.UtcNow.AddHours(7):yyyyMMdd-HHmmss}",
            TriggeredBy = string.IsNullOrWhiteSpace(triggeredBy) ? "System" : triggeredBy,
            SkusProcessed = prices.Count,
            PricesUpdated = updatedCount,
            DurationMs = Math.Max(15, (int)sw.ElapsedMilliseconds),
            Status = "Completed",
            Summary = $"JobCapNhatGiaHangHoa xử lý {prices.Count} SKU theo {discounts.Count} chính sách chiết khấu; cập nhật {updatedCount} đơn giá đại lý.",
            ExecutedAtUtc = nowIso
        };

        _db.PriceSyncJobRuns.Add(run);
        await _db.SaveChangesAsync(ct);
        return run;
    }

    public async Task<object> BuildDashboardSummaryAsync(CancellationToken ct = default)
    {
        var activeBulletins = await _db.BtlBulletins.CountAsync(b => b.Status == "Published", ct);
        var totalBulletins = await _db.BtlBulletins.CountAsync(ct);
        var totalInsurances = await _db.CarInsurances.CountAsync(ct);
        var renewalPending = await _db.CarInsurances.CountAsync(i => i.RenewalStatus == "0" && i.FlagActive == "1", ct);
        var guaranteeClaims = await _db.CarGuaranteeClaims.CountAsync(ct);
        var activeDiscounts = await _db.DealerDiscounts.CountAsync(d => d.FlagActive == "1", ct);
        var networkTenants = await _db.NetworkTenants.CountAsync(ct);

        var contracts = await _db.DealerContracts.AsNoTracking().ToListAsync(ct);
        var contractTotalValue = contracts.Where(c => c.Status != "Cancelled").Sum(c => c.TotalAfterVat);
        var depositTotalValue = contracts.Where(c => c.Status != "Cancelled").Sum(c => c.DepositAmount);
        var invoiceCount = await _db.SalesInvoices.CountAsync(ct);
        var handoverCount = await _db.HandoverMinutes.CountAsync(ct);
        var borrowCount = await _db.BorrowCommitments.CountAsync(ct);
        var cancellationCount = await _db.CancellationMinutes.CountAsync(ct);
        var inventoryRows = await _db.InventoryInbounds.AsNoTracking()
            .Select(i => new { i.Qty, i.ValInAfterDesc })
            .ToListAsync(ct);
        var inventoryQty = inventoryRows.Sum(i => i.Qty);
        var inventoryVal = inventoryRows.Sum(i => i.ValInAfterDesc);

        var subRows = await _db.LicenseSubscriptions.AsNoTracking()
            .Select(s => new { s.OrderStatus, s.TotalCost })
            .ToListAsync(ct);
        var activeSubs = subRows.Count(s => s.OrderStatus == "Active");
        var subRevenue = subRows.Where(s => s.OrderStatus != "Expired").Sum(s => s.TotalCost);
        var runningCampaigns = await _db.OmniCampaigns.CountAsync(c => c.CampaignStatus == "Running", ct);
        var openTickets = await _db.SupportTickets.CountAsync(t => t.TicketStatus != "Closed", ct);
        var overdueTickets = await _db.SupportTickets.CountAsync(t => t.TicketStatus == "Overdue", ct);
        var dealerCount = await _db.MstDealers.CountAsync(d => d.FlagActive == "1", ct);
        var customerCount = await _db.MstCustomers.CountAsync(ct);

        var recentSync = await _db.PriceSyncJobRuns
            .AsNoTracking()
            .OrderByDescending(j => j.ExecutedAtUtc)
            .FirstOrDefaultAsync(ct);

        var dealerStats = contracts
            .GroupBy(c => c.DealerCode)
            .Select(g => new
            {
                dealerCode = g.Key,
                contracts = g.Count(),
                revenue = g.Where(x => x.Status != "Cancelled").Sum(x => x.TotalAfterVat)
            })
            .OrderByDescending(x => x.revenue)
            .Take(6)
            .ToList();

        // Mười hai tháng gần nhất, tính từ hợp đồng thật.
        var month0 = new DateTime(DateTime.UtcNow.AddHours(7).Year, DateTime.UtcNow.AddHours(7).Month, 1).AddMonths(-11);
        var handoverDates = await _db.HandoverMinutes.AsNoTracking().Where(h => h.Status != "Draft").Select(h => h.HandoverDate).ToListAsync(ct);
        var monthlyTrend = Enumerable.Range(0, 12).Select(n => month0.AddMonths(n)).Select(m =>
        {
            var key = m.ToString("yyyy-MM");
            var rows = contracts.Where(c => c.Status != "Cancelled" && c.ContractDate.StartsWith(key, StringComparison.Ordinal)).ToList();
            return new { month = key, contracts = rows.Count, revenue = rows.Sum(c => c.TotalAfterVat), handovers = handoverDates.Count(d => d.StartsWith(key, StringComparison.Ordinal)) };
        }).ToList();
        var todayIso = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        var soonIso = DateTime.UtcNow.AddHours(7).AddDays(30).ToString("yyyy-MM-dd");
        var runningContracts = contracts.Count(c => c.Status == "Signed");
        var openBorrows = await _db.BorrowCommitments.AsNoTracking().Where(b => b.Status != "Returned").Select(b => b.BrToDate).ToListAsync(ct);
        var overdueBorrows = openBorrows.Count(d => !string.IsNullOrWhiteSpace(d) && string.CompareOrdinal(d, todayIso) < 0);
        var pendingGuarantees = await _db.CarGuaranteeClaims.CountAsync(g => g.ClaimStatus == "Pending", ct);
        var draftHandovers = await _db.HandoverMinutes.CountAsync(h => h.Status == "Draft", ct);
        var pendingSubs = await _db.LicenseSubscriptions.CountAsync(s => s.OrderStatus == "Pending", ct);
        var insuranceEnds = await _db.CarInsurances.AsNoTracking().Where(i => i.FlagActive == "1").Select(i => i.InsEndDate).ToListAsync(ct);
        var expiringInsurances = insuranceEnds.Count(d => !string.IsNullOrWhiteSpace(d) && string.CompareOrdinal(d, soonIso) <= 0);

        return new
        {
            kpis = new
            {
                activeBulletins,
                totalBulletins,
                totalInsurances,
                renewalPending,
                guaranteeClaims,
                activeDiscounts,
                networkTenants,
                totalContracts = contracts.Count,
                contractTotalValue,
                depositTotalValue,
                invoiceCount,
                handoverCount,
                borrowCount,
                cancellationCount,
                inventoryQty,
                inventoryVal,
                activeSubs,
                subRevenue,
                runningCampaigns,
                openTickets,
                overdueTickets,
                dealerCount,
                customerCount,
                runningContracts,
                openBorrows = openBorrows.Count,
                overdueBorrows,
                pendingGuarantees,
                draftHandovers,
                pendingSubs,
                expiringInsurances
            },
            lastPriceSync = recentSync,
            dealerStats,
            monthlyTrend
        };
    }
}
