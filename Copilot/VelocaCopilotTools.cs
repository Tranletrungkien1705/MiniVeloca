using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using MiniVeloca.Services;
using VinaCore.Core.Copilot;

namespace MiniVeloca.Copilot;

public sealed class SearchBulletinsTool : IVinaCopilotTool
{
    private readonly IServiceScopeFactory _scopeFactory;

    public SearchBulletinsTool(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public string Name => "search_bulletins";
    public string DisplayName => "Tra cứu Bản tin Kỹ thuật & Chiến dịch VIN";
    public string Description => "Tìm kiếm bản tin kỹ thuật (Btl_Bulletin), mã phụ tùng hoặc số VIN thuộc diện triệu hồi/bảo dưỡng.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["*"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["ban tin", "ky thuat", "bulletin", "trieu hoi", "vin", "phu tung", "ecu", "kiem tra"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
        [new VinaCopilotParameter("query", "string", "Từ khóa bản tin, dòng xe hoặc số VIN", true)];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
        var q = (arguments.TryGetValue("query", out var raw) ? raw?.ToString() : null) ?? string.Empty;
        var norm = VinaVietnameseIntentRouter.Normalize(q);

        var all = await db.BtlBulletins.AsNoTracking().OrderByDescending(b => b.UpdatedAtUtc).ToListAsync(ct);
        var matched = all.Where(b =>
            string.IsNullOrWhiteSpace(norm)
            || norm.Contains("tat ca")
            || norm.Contains("ban tin")
            || VinaVietnameseIntentRouter.Normalize(b.Title).Contains(norm)
            || VinaVietnameseIntentRouter.Normalize(b.BulletinNo).Contains(norm)
            || VinaVietnameseIntentRouter.Normalize(b.VinListJson).Contains(norm)).ToList();

        if (matched.Count == 0) matched = all.Take(5).ToList();

        var rows = matched.Take(8).Select(b => (IReadOnlyList<string>)
        [
            b.BulletinNo,
            b.Title,
            b.BulletinType,
            b.DateExpired,
            b.Status
        ]).ToList();

        return new CopilotToolResult(
            Summary: $"Tìm thấy {matched.Count} bản tin kỹ thuật (Btl_Bulletin) phù hợp trong hệ thống VinaCore Veloca.",
            Table: new CopilotTableData("Bản tin Kỹ thuật & Triệu hồi", ["Số bản tin", "Tiêu đề", "Loại", "Hết hạn", "Trạng thái"], rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Bản tin", "xlsx", "/api/export/excel?module=bulletins"),
                new CopilotExportLink("In PDF Bản tin", "pdf", "/api/export/pdf?module=bulletins")
            ]);
    }
}

public sealed class CheckSubscriptionQuotaTool : IVinaCopilotTool
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CheckSubscriptionQuotaTool(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public string Name => "check_subscription_quota";
    public string DisplayName => "Kiểm tra Hạn mức License & Thuê bao Portal";
    public string Description => "Tra cứu số ghế sử dụng (UsedSeats/QuotaLimit) và trạng thái gói thuê bao Inos_LicSubscriptions của đại lý.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["*"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["quota", "han muc", "license", "thue bao", "subscription", "goi dich vu", "inos"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
        [new VinaCopilotParameter("query", "string", "Tên đại lý hoặc mã gói thuê bao", false)];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();
        var subs = await db.LicenseSubscriptions.AsNoTracking().OrderByDescending(s => s.StartDate).ToListAsync(ct);

        var rows = subs.Select(s => (IReadOnlyList<string>)
        [
            s.OrderNo,
            s.DealerName,
            s.PackageCode,
            $"{s.UsedSeats}/{s.QuotaLimit}",
            s.OrderStatus
        ]).ToList();

        var nearFull = subs.Count(s => s.QuotaLimit > 0 && (double)s.UsedSeats / s.QuotaLimit >= 0.85);
        return new CopilotToolResult(
            Summary: $"Đang theo dõi {subs.Count} thuê bao Inos_LicSubscriptions ({nearFull} đại lý sử dụng >=85% hạn mức ghế).",
            Table: new CopilotTableData("Hạn mức Thuê bao Đại lý", ["Số ĐH", "Đại lý", "Mã gói", "Sử dụng/Quota", "Trạng thái"], rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Thuê bao", "xlsx", "/api/export/excel?module=subscriptions"),
                new CopilotExportLink("In PDF Thuê bao", "pdf", "/api/export/pdf?module=subscriptions")
            ]);
    }
}

public sealed class ExportReportTool : IVinaCopilotTool
{
    public string Name => "export_report";
    public string DisplayName => "Xuất Báo cáo Excel / PDF Hệ sinh thái";
    public string Description => "Tạo liên kết tải xuống báo cáo Excel (.xlsx) hoặc PDF Tiếng Việt chuẩn cho bất kỳ phân hệ nào.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["*"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["xuat bao cao", "export", "tai pdf", "tai excel", "in bao cao", "xlsx", "pdf"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
        [new VinaCopilotParameter("module", "string", "Tên phân hệ: dashboard, bulletins, contracts, handovers, inventory, tickets, dealers", false)];

    public Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = (arguments.TryGetValue("module", out var m) ? m?.ToString() : null)
            ?? (arguments.TryGetValue("query", out var q) ? q?.ToString() : null)
            ?? "dashboard";
        var norm = VinaVietnameseIntentRouter.Normalize(raw);

        var module = norm switch
        {
            var s when s.Contains("ban tin") || s.Contains("bulletin") => "bulletins",
            var s when s.Contains("hop dong") || s.Contains("contract") => "contracts",
            var s when s.Contains("ban giao") || s.Contains("handover") => "handovers",
            var s when s.Contains("kho") || s.Contains("inventory") => "inventory",
            var s when s.Contains("ticket") => "tickets",
            var s when s.Contains("dai ly") || s.Contains("dealer") => "dealers",
            _ => "dashboard"
        };

        return Task.FromResult(new CopilotToolResult(
            Summary: $"Đã chuẩn bị bộ tệp xuất bản Excel (.xlsx) và PDF Tiếng Việt cho phân hệ '{module}'. Bấm nút bên dưới để tải ngay.",
            ExportLinks:
            [
                new CopilotExportLink($"Xuất Excel ({module}.xlsx)", "xlsx", $"/api/export/excel?module={module}"),
                new CopilotExportLink($"In / Tải PDF ({module}.pdf)", "pdf", $"/api/export/pdf?module={module}")
            ]));
    }
}

public sealed class CreateHandoverMinutesTool : IVinaCopilotTool
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CreateHandoverMinutesTool(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public string Name => "create_handover_minutes";
    public string DisplayName => "Lập Biên bản Bàn giao Xe (iDealer)";
    public string Description => "Khởi tạo Biên bản bàn giao xe ô tô (Frm_MinutesHandoverCar) mới xuống DB và sinh link PDF in ký nhận.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Sales", "DealerManager", "Admin"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["ban giao xe", "bien ban ban giao", "handover", "giao xe"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new VinaCopilotParameter("customerName", "string", "Tên khách hàng nhận xe", true),
        new VinaCopilotParameter("phone", "string", "Số điện thoại khách hàng", false),
        new VinaCopilotParameter("code", "string", "Số hợp đồng hoặc số VIN", false)
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();

        var customer = arguments.TryGetValue("customerName", out var c) && !string.IsNullOrWhiteSpace(c?.ToString())
            ? c!.ToString()!.Trim()
            : "Khách hàng Veloca";
        var phone = arguments.TryGetValue("phone", out var p) && !string.IsNullOrWhiteSpace(p?.ToString())
            ? p!.ToString()!.Trim()
            : "0903000111";
        var code = arguments.TryGetValue("code", out var cd) && !string.IsNullOrWhiteSpace(cd?.ToString())
            ? cd!.ToString()!.Trim()
            : $"HDMB-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";

        var item = new HandoverMinutes
        {
            HandoverNo = $"BBBG-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}",
            DlrContractNo = code,
            DealerName = "Veloca Thăng Long 3S",
            CompanyAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
            AuthorizeSignCtrName = "Nguyễn Quang Minh",
            DealerPhoneNo = "02437891122",
            CustomerName = customer,
            CustomerPhoneNo = phone,
            CustomerAddress = "Hà Nội",
            ModelName = "Veloca Tucson 2.0 Dầu Đặc Biệt",
            ColorExtNameVN = "Trắng Ngọc Trai",
            VIN = $"RLUCN81BDPN{Random.Shared.Next(100000, 999999)}",
            EngineNo = $"D4HA-{Random.Shared.Next(100000, 999999)}",
            PromotionalGifts = "Phim cách nhiệt, Thảm sàn 6D",
            OtherNotes = $"Khởi tạo qua VelocaCopilot bởi {actor.FullName ?? actor.UserId}",
            UserAuthorization = actor.FullName ?? actor.UserId,
            HandoverDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd"),
            Status = "Signed"
        };

        db.HandoverMinutes.Add(item);
        await db.SaveChangesAsync(ct);

        return new CopilotToolResult(
            Summary: $"Đã lập thành công Biên bản bàn giao xe **{item.HandoverNo}** cho khách hàng **{item.CustomerName}** (VIN {item.VIN}).",
            EntityCode: item.HandoverNo,
            Table: new CopilotTableData("Biên bản Bàn giao Xe vừa tạo", ["Số BBBG", "Khách hàng", "Số HĐMB", "VIN", "Ngày giao"],
                [[item.HandoverNo, item.CustomerName, item.DlrContractNo, item.VIN, item.HandoverDate]]),
            ExportLinks:
            [
                new CopilotExportLink("In PDF Biên bản Bàn giao", "pdf", $"/api/idealer/handovers/{item.Id}/pdf")
            ]);
    }
}

public sealed class CreateBorrowCommitmentTool : IVinaCopilotTool
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CreateBorrowCommitmentTool(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public string Name => "create_borrow_commitment";
    public string DisplayName => "Lập Cam kết Mượn xe (iDealer)";
    public string Description => "Tạo mới Giấy cam kết mượn xe (Frm_CommitmentBorrowCar) và sinh link PDF pháp lý.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Sales", "DealerManager", "Admin"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["muon xe", "cam ket muon", "borrow", "giay muon xe"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new VinaCopilotParameter("customerName", "string", "Tên khách hàng mượn xe", true),
        new VinaCopilotParameter("code", "string", "Số hợp đồng hoặc VIN", false)
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VelocaDbContext>();

        var customer = arguments.TryGetValue("customerName", out var c) && !string.IsNullOrWhiteSpace(c?.ToString())
            ? c!.ToString()!.Trim()
            : "Khách hàng Veloca";
        var code = arguments.TryGetValue("code", out var cd) && !string.IsNullOrWhiteSpace(cd?.ToString())
            ? cd!.ToString()!.Trim()
            : $"HDMB-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";

        var item = new BorrowCommitment
        {
            BorrowNo = $"CKMX-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}",
            DealerName = "Veloca Thăng Long 3S",
            CompanyAddress = "Số 18 Phạm Hùng, Hà Nội",
            DealerPhoneNo = "02437891122",
            CustomerName = customer,
            DlrContractNo = code,
            ModelName = "Veloca Accent 1.5 AT Đặc Biệt",
            ColorExtNameVN = "Đỏ Đô",
            ContractType = "Trả góp",
            UnitPrice = 569_000_000m,
            TotalPmtVal = 170_700_000m,
            VIN = $"RLUAC41CAPN{Random.Shared.Next(100000, 999999)}",
            BrReason = "Mượn xe đi đăng ký biển số & chờ giải ngân ngân hàng",
            BrFromDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd"),
            BrToDate = DateTime.UtcNow.AddHours(7).AddDays(7).ToString("yyyy-MM-dd"),
            SalesAdvisor = actor.FullName ?? actor.UserId,
            UserAuthorization = "Nguyễn Quang Minh",
            Status = "Active"
        };

        db.BorrowCommitments.Add(item);
        await db.SaveChangesAsync(ct);

        return new CopilotToolResult(
            Summary: $"Đã lập Giấy cam kết mượn xe **{item.BorrowNo}** cho **{item.CustomerName}** (hạn trả {item.BrToDate}).",
            EntityCode: item.BorrowNo,
            ExportLinks:
            [
                new CopilotExportLink("In PDF Cam kết Mượn xe", "pdf", $"/api/idealer/borrows/{item.Id}/pdf")
            ]);
    }
}

public sealed class RunPriceSyncJobTool : IVinaCopilotTool
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RunPriceSyncJobTool(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public string Name => "run_price_sync_job";
    public string DisplayName => "Chạy Job Cập nhật Giá Hàng hóa (JobCapNhatGiaHangHoa)";
    public string Description => "Tính toán lại giá đại lý theo chính sách chiết khấu MapDealerDiscount và ghi nhật ký đồng bộ.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "Accountant", "DealerManager"];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["dong bo gia", "cap nhat gia", "chay job", "price sync", "bang gia"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
        [new VinaCopilotParameter("query", "string", "Ghi chú đợt chạy đồng bộ giá", false)];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var ops = scope.ServiceProvider.GetRequiredService<VelocaOperationsService>();
        var run = await ops.RunPriceSyncJobAsync(actor.Email ?? actor.FullName ?? actor.UserId, ct);

        return new CopilotToolResult(
            Summary: $"Đã chạy thành công {run.JobCode}: xử lý {run.SkusProcessed} SKU, cập nhật {run.PricesUpdated} đơn giá đại lý trong {run.DurationMs} ms.",
            EntityCode: run.JobCode,
            Table: new CopilotTableData("Kết quả JobCapNhatGiaHangHoa", ["Mã Job", "Số SKU", "Đã cập nhật", "Thời gian", "Trạng thái"],
                [[run.JobCode, run.SkusProcessed.ToString(), run.PricesUpdated.ToString(), $"{run.DurationMs} ms", run.Status]]),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Bảng giá mới", "xlsx", "/api/export/excel?module=prices")
            ]);
    }
}
