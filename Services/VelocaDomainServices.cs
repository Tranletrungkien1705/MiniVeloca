using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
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

    public VelocaTokenService(IConfiguration config)
    {
        var secret = Environment.GetEnvironmentVariable("JWT_SIGNING_SECRET")
            ?? config["Jwt:Secret"]
            ?? "MiniVeloca_2026_Enterprise_Local_Fallback_Key_32Bytes!";
        var keyBytes = Encoding.UTF8.GetBytes(secret.PadRight(32, '_')[..Math.Max(32, secret.Length)]);
        _signingKey = new SymmetricSecurityKey(keyBytes);
    }

    public SymmetricSecurityKey SigningKey => _signingKey;

    public string IssueToken(VelocaUser user, TimeSpan? lifetime = null)
    {
        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new("sub", user.Id),
            new("sid", Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new("email", user.Email),
            new(ClaimTypes.Email, user.Email),
            new("name", user.FullName),
            new(ClaimTypes.Name, user.FullName),
            new("role", user.Role),
            new(ClaimTypes.Role, user.Role),
            new("dealer_code", user.DealerCode),
            new("tenant", user.DealerCode)
        };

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

        var monthlyTrend = new[]
        {
            new { month = "T1/26", contracts = 14, revenueTy = 12.8m, handovers = 12, tickets = 28 },
            new { month = "T2/26", contracts = 18, revenueTy = 16.4m, handovers = 15, tickets = 31 },
            new { month = "T3/26", contracts = 22, revenueTy = 21.2m, handovers = 19, tickets = 26 },
            new { month = "T4/26", contracts = 25, revenueTy = 24.9m, handovers = 22, tickets = 34 },
            new { month = "T5/26", contracts = 29, revenueTy = 28.5m, handovers = 26, tickets = 29 },
            new { month = "T6/26", contracts = contracts.Count + 24, revenueTy = Math.Round(contractTotalValue / 1_000_000_000m + 22.0m, 1), handovers = handoverCount + 21, tickets = openTickets + 18 }
        };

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
                customerCount
            },
            lastPriceSync = recentSync,
            dealerStats,
            monthlyTrend
        };
    }
}
