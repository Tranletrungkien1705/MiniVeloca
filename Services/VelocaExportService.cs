using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using VinaCore.Core.Excel;
using VinaCore.Core.Pdf;

namespace MiniVeloca.Services;

public sealed record ExportTableRequest(
    string? Title,
    string? Subtitle,
    string? FileName,
    List<string>? Columns,
    List<List<JsonElement>>? Rows);

public sealed class VelocaExportService
{
    private readonly VelocaDbContext _db;

    public VelocaExportService(VelocaDbContext db)
    {
        _db = db;
    }

    public async Task<(byte[] Bytes, string FileName)> ExportExcelAsync(string? module, CancellationToken ct = default)
    {
        var key = (module ?? "dashboard").Trim().ToLowerInvariant();
        if (key == "dashboard")
        {
            var sheets = await BuildDashboardWorkbookSheetsAsync(ct);
            return (VinaExcelWriter.GenerateMultiSheet(sheets), $"MiniVeloca-BaoCaoTongHop-{DateTime.UtcNow.AddHours(7):yyyyMMdd}.xlsx");
        }

        var sheet = await BuildSingleModuleSheetAsync(key, ct);
        return (VinaExcelWriter.GenerateMultiSheet([sheet]), $"MiniVeloca-{sheet.Name}-{DateTime.UtcNow.AddHours(7):yyyyMMdd}.xlsx");
    }

    public async Task<(byte[] Bytes, string FileName)> ExportPdfAsync(string? module, CancellationToken ct = default)
    {
        var key = (module ?? "dashboard").Trim().ToLowerInvariant();
        var req = await BuildPdfRequestAsync(key, ct);
        var slug = key == "dashboard" ? "BaoCaoTongHop" : SanitizeSlug(key);
        return (VinaPdfWriter.Generate(req), $"MiniVeloca-{slug}-{DateTime.UtcNow.AddHours(7):yyyyMMdd}.pdf");
    }

    public byte[] ExportTableExcel(ExportTableRequest req)
    {
        var cols = req.Columns is { Count: > 0 } ? req.Columns : ["Dữ liệu"];
        var rows = (req.Rows ?? [])
            .Select(r => (IReadOnlyList<object?>)Enumerable.Range(0, cols.Count)
                .Select(i => i < r.Count ? JsonCellToObject(r[i]) : "")
                .ToArray())
            .ToList();

        var excelCols = cols.Select(h => new VinaExcelColumn(h, VinaExcelFormat.Text)).ToList();
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU MINIVELOCA" : req.Title.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle)
            ? $"MiniVeloca Enterprise • Xuất lúc {DateTime.UtcNow.AddHours(7):dd/MM/yyyy HH:mm} (UTC+7)"
            : req.Subtitle.Trim();

        return VinaExcelWriter.GenerateSingleSheet("DuLieu", excelCols, rows, title, subtitle);
    }

    public byte[] ExportTablePdf(ExportTableRequest req)
    {
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU MINIVELOCA" : req.Title.Trim();
        var cols = req.Columns is { Count: > 0 } ? req.Columns : ["Nội dung"];
        var rows = (req.Rows ?? [])
            .Select(r => (IReadOnlyList<string>)Enumerable.Range(0, cols.Count)
                .Select(i => i < r.Count ? JsonCellToString(r[i]) : "")
                .ToList())
            .ToList();

        var pdfCols = cols.Select(c => new VinaPdfColumn(c, 1.0, false)).ToList();
        return VinaPdfWriter.Generate(new VinaPdfDocumentRequest
        {
            Title = title,
            Subtitle = string.IsNullOrWhiteSpace(req.Subtitle)
                ? $"Xuất dữ liệu trực tiếp theo màn hình ({rows.Count} bản ghi)"
                : req.Subtitle.Trim(),
            SystemName = "MiniVeloca Enterprise",
            DocumentCode = $"SCR-{DateTime.UtcNow.AddHours(7):yyyyMMdd}",
            Landscape = cols.Count > 5,
            Columns = pdfCols,
            Rows = rows,
            SignOff = new VinaPdfSignOff("Người lập biểu", "Nhân viên vận hành", "Phê duyệt", "Quản lý Đại lý")
        });
    }

    public byte[] GenerateHandoverPdf(HandoverMinutes item)
    {
        var checklistLabels = new (string Key, string Label)[]
        {
            ("FlagGoodExternal", "I.1 Ngoại thất xe không trầy xước, móp méo, rỉ sét"),
            ("FlagGoodTire", "I.2 Lốp xe đạt tiêu chuẩn và đủ áp suất quy định"),
            ("FlagGoodSideMirror", "I.3 Kính chiếu hậu & cụm đèn mới, nguyên vẹn"),
            ("FlagEnoughOil", "II.1 Đủ dầu động cơ, máy nổ êm ổn định"),
            ("FlagEnoughBrakeFluid", "II.2 Đủ dầu phanh, dầu trợ lực lái & nước làm mát"),
            ("FlagGoodBrakeSystem", "III.1 Hệ thống phanh chính & phanh tay hoạt động tốt"),
            ("FlagGoodLightingSystem", "III.2 Hệ thống đèn pha, xi-nhan, còi & đồng hồ báo tốt"),
            ("FlagGoodAirCondition", "IV.1 Hệ thống điều hòa & âm thanh hoạt động ổn định"),
            ("FlagVehicleEquipmentKit", "V.1 Bộ dụng cụ theo xe (kích, tuýp, bánh dự phòng, 2 chìa khóa)"),
            ("FlagSalesInvoiceOriginal", "VI.1 Bản chính Hóa đơn GTGT & Phiếu xuất xưởng / Tờ khai"),
            ("FlagWarrantyBook", "VI.2 Sổ bảo hành, Sách hướng dẫn & Hotline dịch vụ 24/7")
        };

        var checkState = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var parsed = JsonSerializer.Deserialize<Dictionary<string, bool>>(item.ChecklistJson);
            if (parsed is not null) checkState = parsed;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[MiniVeloca] Handover checklist JSON parse fallback ({ex.GetType().Name})");
        }

        var rows = checklistLabels.Select((c, idx) =>
        {
            var ok = !checkState.TryGetValue(c.Key, out var val) || val;
            return (IReadOnlyList<string>)[(idx + 1).ToString(), c.Label, ok ? "Đạt ✓" : "Kiểm tra lại"];
        }).ToList();

        if (!string.IsNullOrWhiteSpace(item.PromotionalGifts))
        {
            rows.Add([(rows.Count + 1).ToString(), $"Quà tặng khuyến mại: {item.PromotionalGifts}", "Đã bàn giao"]);
        }

        return VinaPdfWriter.Generate(new VinaPdfDocumentRequest
        {
            Title = "BIÊN BẢN BÀN GIAO XE Ô TÔ",
            Subtitle = $"Căn cứ Hợp đồng mua bán số: {item.DlrContractNo} • Tình trạng: {item.Status}",
            SystemName = "MiniVeloca iDealer",
            DocumentCode = item.HandoverNo,
            MetaLines =
            [
                $"Bên giao (Đại lý): {item.DealerName} ({item.DealerPhoneNo})",
                $"Đại diện giao: {item.AuthorizeSignCtrName}",
                $"Bên nhận (KH): {item.CustomerName} ({item.CustomerPhoneNo})",
                $"Xe: {item.ModelName} • Màu: {item.ColorExtNameVN} • VIN: {item.VIN} • Số máy: {item.EngineNo}"
            ],
            Kpis =
            [
                new VinaPdfKpi("Số biên bản", item.HandoverNo),
                new VinaPdfKpi("Số khung VIN", item.VIN),
                new VinaPdfKpi("Ngày bàn giao", item.HandoverDate),
                new VinaPdfKpi("Lái thử kiểm tra", item.FlagTestDrive ? "Đã lái thử ✓" : "Không")
            ],
            Columns =
            [
                new VinaPdfColumn("STT", 0.4),
                new VinaPdfColumn("Hạng mục kiểm tra PDI & Hồ sơ bàn giao", 3.4),
                new VinaPdfColumn("Kết quả", 1.0)
            ],
            Rows = rows,
            SignOff = new VinaPdfSignOff(
                "ĐẠI DIỆN BÊN GIAO",
                $"{item.AuthorizeSignCtrName} / TVBH: {item.UserAuthorization}",
                "KHÁCH HÀNG / BÊN NHẬN",
                item.CustomerName),
            FooterNote = $"MiniVeloca iDealer • {item.CompanyAddress} • Ghi chú: {item.OtherNotes}"
        });
    }

    public byte[] GenerateBorrowPdf(BorrowCommitment item)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Số hợp đồng mua bán", item.DlrContractNo },
            new[] { "Dòng xe & Màu sắc", $"{item.ModelName} — {item.ColorExtNameVN}" },
            new[] { "Số khung (VIN)", item.VIN },
            new[] { "Hình thức thanh toán", item.ContractType },
            new[] { "Giá bán theo hợp đồng", $"{item.UnitPrice:N0} đ" },
            new[] { "Số tiền đã thanh toán", $"{item.TotalPmtVal:N0} đ" },
            new[] { "Thời gian mượn xe", $"Từ {item.BrFromDate} đến {item.BrToDate}" },
            new[] { "Lý do mượn xe", item.BrReason },
            new[] { "Tư vấn bán hàng phụ trách", item.SalesAdvisor }
        };

        return VinaPdfWriter.Generate(new VinaPdfDocumentRequest
        {
            Title = "GIẤY CAM KẾT MƯỢN XE Ô TÔ",
            Subtitle = $"Chứng từ quản lý xe cho mượn đại lý • Trạng thái: {item.Status}",
            SystemName = "MiniVeloca iDealer",
            DocumentCode = item.BorrowNo,
            MetaLines =
            [
                $"Đại lý: {item.DealerName} • ĐC: {item.CompanyAddress} • ĐT: {item.DealerPhoneNo}",
                $"Khách hàng cam kết: {item.CustomerName}"
            ],
            Kpis =
            [
                new VinaPdfKpi("Mã cam kết", item.BorrowNo),
                new VinaPdfKpi("Giá trị xe", $"{item.UnitPrice:N0} đ"),
                new VinaPdfKpi("Đã thanh toán", $"{item.TotalPmtVal:N0} đ"),
                new VinaPdfKpi("Hạn hoàn trả", item.BrToDate)
            ],
            Columns =
            [
                new VinaPdfColumn("Khoản mục cam kết", 1.4),
                new VinaPdfColumn("Nội dung chi tiết", 3.2)
            ],
            Rows = rows,
            SignOff = new VinaPdfSignOff(
                "ĐẠI DIỆN ĐẠI LÝ",
                item.UserAuthorization,
                "BÊN MƯỢN XE (KHÁCH HÀNG)",
                item.CustomerName),
            FooterNote = "Khách hàng cam kết chịu mọi trách nhiệm pháp lý và bảo quản tài sản trong thời gian mượn xe."
        });
    }

    public byte[] GenerateCancellationPdf(CancellationMinutes item)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Loại biên bản hủy", item.CancelCtrTypeName },
            new[] { "Số hợp đồng gốc & Ngày ký", $"{item.DlrContractNo} (ngày {item.ContractDate})" },
            new[] { "Chủ thể hợp đồng (Bên mua)", $"{item.CustomerName} • CCCD: {item.IDCardNo} • SĐT: {item.CustomerPhoneNo}" },
            new[] { "Địa chỉ khách hàng", item.CustomerAddress },
            new[] { "Xe đặt mua", $"{item.ModelName} — Màu: {item.ColorExtNameVN}" },
            new[] { "Giá trị xe trên hợp đồng", $"{item.UnitPrice:N0} đ" },
            new[] { "Tổng tiền khách đã thanh toán", $"{item.TotalPmtVal:N0} đ" },
            new[] { "Số tiền đề nghị hoàn trả", $"{item.DepositRefundVal:N0} đ" },
            new[] { "Tài khoản nhận hoàn tiền", $"STK {item.BankAccountNo} — {item.BankName}" },
            new[] { "Lý do hủy / thanh lý", item.CancelReason }
        };

        return VinaPdfWriter.Generate(new VinaPdfDocumentRequest
        {
            Title = "BIÊN BẢN HỦY & THANH LÝ HỢP ĐỒNG",
            Subtitle = $"Hồ sơ hoàn cọc & thanh lý hợp đồng đại lý • Trạng thái: {item.Status}",
            SystemName = "MiniVeloca iDealer",
            DocumentCode = item.CancelCtrNo,
            MetaLines =
            [
                $"Bên bán: {item.DealerName} • MST: {item.TaxCode} • ĐC: {item.CompanyAddress}",
                $"Đại diện ký: {item.AuthorizeSignCtrName}"
            ],
            Kpis =
            [
                new VinaPdfKpi("Số biên bản hủy", item.CancelCtrNo),
                new VinaPdfKpi("Giá trị HĐ gốc", $"{item.UnitPrice:N0} đ"),
                new VinaPdfKpi("Đã thanh toán", $"{item.TotalPmtVal:N0} đ"),
                new VinaPdfKpi("Hoàn trả khách", $"{item.DepositRefundVal:N0} đ")
            ],
            Columns =
            [
                new VinaPdfColumn("Thông tin thanh lý", 1.5),
                new VinaPdfColumn("Nội dung xác nhận giữa hai bên", 3.1)
            ],
            Rows = rows,
            SignOff = new VinaPdfSignOff(
                "ĐẠI DIỆN BÊN BÁN",
                item.AuthorizeSignCtrName,
                "ĐẠI DIỆN BÊN MUA",
                item.CustomerName),
            FooterNote = "Hai bên xác nhận chấm dứt quyền và nghĩa vụ phát sinh từ hợp đồng nêu trên sau khi hoàn tất hoàn tiền."
        });
    }

    private async Task<List<VinaExcelSheet>> BuildDashboardWorkbookSheetsAsync(CancellationToken ct)
    {
        var contracts = await _db.DealerContracts.AsNoTracking().ToListAsync(ct);
        var bulletins = await _db.BtlBulletins.AsNoTracking().ToListAsync(ct);
        var inventory = await _db.InventoryInbounds.AsNoTracking().ToListAsync(ct);
        var tickets = await _db.SupportTickets.AsNoTracking().ToListAsync(ct);
        var dealers = await _db.MstDealers.AsNoTracking().ToListAsync(ct);
        var subs = await _db.LicenseSubscriptions.AsNoTracking().ToListAsync(ct);

        var summaryRows = new List<IReadOnlyList<object?>>
        {
            new object?[] { "VinaCore Veloca Core", "Bản tin kỹ thuật đang mở (Published)", bulletins.Count(b => b.Status == "Published"), "Bản tin" },
            new object?[] { "VinaCore Veloca Core", "Hợp đồng bảo hiểm thân vỏ", await _db.CarInsurances.CountAsync(ct), "Hợp đồng" },
            new object?[] { "Veloca.iDealer", "Tổng hợp đồng mua bán xe (SSE_Contract)", contracts.Count, "Hợp đồng" },
            new object?[] { "Veloca.iDealer", "Tổng giá trị hợp đồng hiệu lực", contracts.Where(c => c.Status != "Cancelled").Sum(c => c.TotalAfterVat), "VNĐ" },
            new object?[] { "Veloca.iDealer", "Tổng số lượng nhập kho QR/Serial", inventory.Sum(i => i.Qty), "Đơn vị" },
            new object?[] { "VelocaPortal", "Thuê bao License đang hoạt động", subs.Count(s => s.OrderStatus == "Active"), "Gói" },
            new object?[] { "VelocaPortal", "eTicket đang xử lý / quá hạn SLA", tickets.Count(t => t.TicketStatus != "Closed"), "Ticket" },
            new object?[] { "Master Data", "Đại lý 3S/2S/1S toàn quốc", dealers.Count, "Đại lý" }
        };

        return
        [
            new VinaExcelSheet(
                Name: "TongHopBI",
                Title: "BÁO CÁO ĐIỀU HÀNH HỆ SINH THÁI MINIVELOCA",
                Subtitle: $"Xuất lúc {DateTime.UtcNow.AddHours(7):dd/MM/yyyy HH:mm} (UTC+7)",
                Columns:
                [
                    new VinaExcelColumn("Phân hệ", VinaExcelFormat.Text),
                    new VinaExcelColumn("Chỉ tiêu tổng hợp", VinaExcelFormat.Text),
                    new VinaExcelColumn("Giá trị", VinaExcelFormat.CurrencyVnd),
                    new VinaExcelColumn("Đơn vị", VinaExcelFormat.Text)
                ],
                Rows: summaryRows),
            await BuildSingleModuleSheetAsync("contracts", ct),
            await BuildSingleModuleSheetAsync("bulletins", ct),
            await BuildSingleModuleSheetAsync("inventory", ct),
            await BuildSingleModuleSheetAsync("tickets", ct),
            await BuildSingleModuleSheetAsync("dealers", ct)
        ];
    }

    private async Task<VinaExcelSheet> BuildSingleModuleSheetAsync(string key, CancellationToken ct)
    {
        switch (key)
        {
            case "bulletins":
                var btl = await _db.BtlBulletins.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("BanTinKyThuat",
                    [new("Số bản tin"), new("Mã hiển thị"), new("Tiêu đề chiến dịch"), new("Loại"), new("Hết hạn"), new("Số VIN", VinaExcelFormat.Integer), new("Trạng thái")],
                    btl.Select(x => (IReadOnlyList<object?>)[x.BulletinNo, x.BulletinNoUser, x.Title, x.BulletinType, x.DateExpired, x.VinCount, x.Status]).ToList(),
                    "DANH SÁCH BẢN TIN KỸ THUẬT (Btl_Bulletin)");

            case "insurances":
                var ins = await _db.CarInsurances.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("BaoHiemXe",
                    [new("Số HĐ BH"), new("Biển số"), new("Số VIN"), new("Khách hàng"), new("Hãng BH"), new("Hết hạn"), new("Phí BH", VinaExcelFormat.CurrencyVnd), new("Liên hệ"), new("Tái tục")],
                    ins.Select(x => (IReadOnlyList<object?>)[x.InsContractNo, x.PlateNo, x.VIN, x.CustomerName, x.InsName, x.InsEndDate, x.PremiumAmount, x.ContactStatus, x.RenewalStatus == "1" ? "Đã tái tục" : "Chưa tái tục"]).ToList(),
                    "DANH SÁCH BẢO HIỂM XE (Car_CarInsurance)");

            case "guarantees":
                var grt = await _db.CarGuaranteeClaims.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("BaoHanh",
                    [new("Mã phiếu BH"), new("Biển số"), new("VIN"), new("Model"), new("Đại lý"), new("Mô tả lỗi"), new("Chi phí", VinaExcelFormat.CurrencyVnd), new("Trạng thái")],
                    grt.Select(x => (IReadOnlyList<object?>)[x.CarGrtNo, x.PlateNo, x.VIN, x.ProductGrpCode, x.DealerCode, x.IssueDesc, x.ClaimAmount, x.ClaimStatus]).ToList(),
                    "YÊU CẦU BẢO HÀNH XE (Car_GuaranteeDtl)");

            case "discounts":
                var dsc = await _db.DealerDiscounts.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("ChietKhauDaiLy",
                    [new("Mã CK"), new("Mã ĐL"), new("Tên đại lý"), new("Model"), new("Loại"), new("Tỷ lệ %", VinaExcelFormat.Decimal), new("Số tiền", VinaExcelFormat.CurrencyVnd), new("Từ ngày"), new("Đến ngày")],
                    dsc.Select(x => (IReadOnlyList<object?>)[x.DiscountCode, x.DealerCode, x.DealerName, x.ModelCode, x.DiscountType, x.DiscountRate, x.DiscountAmount, x.EffDateStart, x.EffDateEnd]).ToList(),
                    "CHÍNH SÁCH CHIẾT KHẤU ĐẠI LÝ (MapDealerDiscount)");

            case "contracts":
                var ctr = await _db.DealerContracts.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("HopDong_iDealer",
                    [new("Số HĐ"), new("Ngày ký"), new("Đại lý"), new("Khách hàng"), new("Dòng xe"), new("VIN"), new("Đặt cọc", VinaExcelFormat.CurrencyVnd), new("Tổng sau VAT", VinaExcelFormat.CurrencyVnd), new("Trạng thái")],
                    ctr.Select(x => (IReadOnlyList<object?>)[x.ContractNo, x.ContractDate, x.DealerCode, x.CustomerName, x.ModelName, x.VIN, x.DepositAmount, x.TotalAfterVat, x.Status]).ToList(),
                    "HỢP ĐỒNG MUA BÁN XE ĐẠI LÝ (SSE_Contract)");

            case "invoices":
                var inv = await _db.SalesInvoices.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("HoaDon_iDealer",
                    [new("Số HĐ"), new("Ký hiệu"), new("Ngày HĐ"), new("Số HĐMB"), new("MST"), new("Khách hàng"), new("Trước thuế", VinaExcelFormat.CurrencyVnd), new("Tổng TT", VinaExcelFormat.CurrencyVnd), new("Trạng thái")],
                    inv.Select(x => (IReadOnlyList<object?>)[x.InvoiceNo, x.SerialNo, x.InvoiceDate, x.ContractNo, x.TaxCode, x.CustomerName, x.SubTotal, x.TotalAmount, x.Status]).ToList(),
                    "HÓA ĐƠN BÁN HÀNG ĐẠI LÝ (SSE_Invoice)");

            case "handovers":
                var ho = await _db.HandoverMinutes.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("BanGiaoXe",
                    [new("Số BBBG"), new("Số HĐMB"), new("Đại lý"), new("Khách hàng"), new("Dòng xe"), new("VIN"), new("Ngày bàn giao"), new("Trạng thái")],
                    ho.Select(x => (IReadOnlyList<object?>)[x.HandoverNo, x.DlrContractNo, x.DealerName, x.CustomerName, x.ModelName, x.VIN, x.HandoverDate, x.Status]).ToList(),
                    "BIÊN BẢN BÀN GIAO XE (Frm_MinutesHandoverCar)");

            case "borrows":
                var brw = await _db.BorrowCommitments.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("CamKetMuonXe",
                    [new("Số CK"), new("Số HĐMB"), new("Khách hàng"), new("Dòng xe"), new("VIN"), new("Từ ngày"), new("Đến ngày"), new("Đã TT", VinaExcelFormat.CurrencyVnd), new("Trạng thái")],
                    brw.Select(x => (IReadOnlyList<object?>)[x.BorrowNo, x.DlrContractNo, x.CustomerName, x.ModelName, x.VIN, x.BrFromDate, x.BrToDate, x.TotalPmtVal, x.Status]).ToList(),
                    "CAM KẾT MƯỢN XE (Frm_CommitmentBorrowCar)");

            case "cancellations":
                var cnc = await _db.CancellationMinutes.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("HuyHopDong",
                    [new("Số BB Hủy"), new("Số HĐMB"), new("Khách hàng"), new("Dòng xe"), new("Đã TT", VinaExcelFormat.CurrencyVnd), new("Hoàn cọc", VinaExcelFormat.CurrencyVnd), new("Ngân hàng"), new("Trạng thái")],
                    cnc.Select(x => (IReadOnlyList<object?>)[x.CancelCtrNo, x.DlrContractNo, x.CustomerName, x.ModelName, x.TotalPmtVal, x.DepositRefundVal, x.BankName, x.Status]).ToList(),
                    "BIÊN BẢN HỦY HỢP ĐỒNG (Frm_CancellationContract)");

            case "inventory":
                var invn = await _db.InventoryInbounds.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("KhoQR_Serial",
                    [new("Phiếu nhập"), new("Kho nhập"), new("Mã SP"), new("Sản phẩm"), new("SL", VinaExcelFormat.Integer), new("Thành tiền", VinaExcelFormat.CurrencyVnd), new("QR Code"), new("Số Lô"), new("Serial/VIN"), new("KCS")],
                    invn.Select(x => (IReadOnlyList<object?>)[x.InvInNo, x.InvName, x.ProductCode, x.ProductName, x.Qty, x.ValInAfterDesc, x.QRCode, x.ProductLotNo, x.SerialNo, x.UserKCS]).ToList(),
                    "NHẬP KHO QR / LOT / SERIAL (InvF_InventoryIn)");

            case "subscriptions":
                var subs = await _db.LicenseSubscriptions.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("ThueBaoLicense",
                    [new("Số ĐH"), new("Đại lý"), new("Gói"), new("Chu kỳ"), new("Phí", VinaExcelFormat.CurrencyVnd), new("Ghế dùng", VinaExcelFormat.Integer), new("Hạn mức", VinaExcelFormat.Integer), new("Hết hạn"), new("Trạng thái")],
                    subs.Select(x => (IReadOnlyList<object?>)[x.OrderNo, x.DealerName, x.PackageName, x.SubscriptionType, x.TotalCost, x.UsedSeats, x.QuotaLimit, x.EndDate, x.OrderStatus]).ToList(),
                    "THUÊ BAO LICENSE PORTAL (Inos_LicSubscriptions)");

            case "campaigns":
                var cpn = await _db.OmniCampaigns.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("ChienDichCSKH",
                    [new("Mã CD"), new("Tên chiến dịch"), new("Loại"), new("Bắt đầu"), new("Kết thúc"), new("KH", VinaExcelFormat.Integer), new("Tỷ lệ gọi", VinaExcelFormat.Decimal), new("Trạng thái")],
                    cpn.Select(x => (IReadOnlyList<object?>)[x.CampaignCode, x.CampaignName, x.CampaignTypeName, x.DTimeStart, x.DTimeEnd, x.QtyCustomer, x.CallRate, x.CampaignStatus]).ToList(),
                    "CHIẾN DỊCH ĐA KÊNH (Cpn_Campaign)");

            case "tickets":
                var tks = await _db.SupportTickets.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("ETicket_SLA",
                    [new("Mã Ticket"), new("Tiêu đề"), new("Khách hàng"), new("SĐT"), new("Ưu tiên"), new("SLA"), new("Hạn xử lý"), new("Trạng thái")],
                    tks.Select(x => (IReadOnlyList<object?>)[x.TicketCode, x.TicketName, x.CustomerName, x.CustomerPhoneNo, x.TicketPriority, x.SLALevel, x.TicketDeadline, x.TicketStatus]).ToList(),
                    "HỆ THỐNG HỖ TRỢ ETICKET (ET_Ticket)");

            case "customers":
                var cus = await _db.MstCustomers.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("KhachHang",
                    [new("Mã KH"), new("Tên khách hàng"), new("Loại"), new("SĐT"), new("Email"), new("MST"), new("Tỉnh/TP"), new("Đại lý")],
                    cus.Select(x => (IReadOnlyList<object?>)[x.CustomerCode, x.CustomerName, x.CustomerType, x.Phone, x.Email, x.TaxCode, x.ProvinceName, x.DealerCode]).ToList(),
                    "DANH MỤC KHÁCH HÀNG (Mst_Customer)");

            case "models":
                var mdls = await _db.MstCarModels.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("DongXe",
                    [new("Mã Model"), new("Tên dòng xe"), new("Phân khúc"), new("Động cơ"), new("Số chỗ", VinaExcelFormat.Integer), new("Bảo hành (tháng)", VinaExcelFormat.Integer), new("Giá niêm yết", VinaExcelFormat.CurrencyVnd)],
                    mdls.Select(x => (IReadOnlyList<object?>)[x.ModelCode, x.ModelName, x.Segment, x.EngineSpec, x.Seats, x.WarrantyMonths, x.BaseRetailPrice]).ToList(),
                    "DANH MỤC DÒNG XE & THÔNG SỐ");

            case "prices":
                var prs = await _db.MstPrdPrices.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("BangGia",
                    [new("Mã bảng giá"), new("Mã SP"), new("Tên sản phẩm"), new("Giá đại lý", VinaExcelFormat.CurrencyVnd), new("Giá bán lẻ", VinaExcelFormat.CurrencyVnd), new("Hiệu lực từ"), new("Đến")],
                    prs.Select(x => (IReadOnlyList<object?>)[x.PrdPriceCode, x.ProductCode, x.ProductName, x.DealerPrice, x.RetailPrice, x.EffDateStart, x.EffDateEnd]).ToList(),
                    "BẢNG GIÁ SẢN PHẨM & PHỤ TÙNG (Mst_PrdPrice)");

            case "catalogs":
                var cats = await _db.MstCatalogEntries.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("DanhMucNganHangKhuVucKTV",
                    [new("Nhóm"), new("Mã"), new("Tên danh mục"), new("Khu vực"), new("SĐT"), new("Email"), new("Chi tiết")],
                    cats.Select(x => (IReadOnlyList<object?>)[x.CatalogType, x.Code, x.Name, x.Region, x.Phone, x.Email, x.DetailValue]).ToList(),
                    "NGÂN HÀNG / KHU VỰC / KỸ THUẬT VIÊN");

            case "columns":
                var cols = await _db.MstColumnConfigs.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("CauHinhCotDong",
                    [new("Bảng"), new("Tên cột"), new("Định dạng"), new("Mô tả"), new("Thứ tự", VinaExcelFormat.Integer), new("Hiển thị")],
                    cols.Select(x => (IReadOnlyList<object?>)[x.TableName, x.ColumnName, x.ColumnFormat, x.ColumnDesc, x.DisplayOrder, x.IsVisible ? "Có" : "Ẩn"]).ToList(),
                    "CẤU HÌNH CỘT ĐỘNG (Mst_ColumnConfig)");

            case "price-sync":
                var jobs = await _db.PriceSyncJobRuns.AsNoTracking().OrderByDescending(j => j.ExecutedAtUtc).Take(100).ToListAsync(ct);
                return new VinaExcelSheet("JobCapNhatGia",
                    [new("Mã Job"), new("Người kích hoạt"), new("SKU xử lý", VinaExcelFormat.Integer), new("Giá cập nhật", VinaExcelFormat.Integer), new("Thời gian (ms)", VinaExcelFormat.Integer), new("Trạng thái"), new("Chi tiết kết quả"), new("Thời điểm UTC")],
                    jobs.Select(x => (IReadOnlyList<object?>)[x.JobCode, x.TriggeredBy, x.SkusProcessed, x.PricesUpdated, x.DurationMs, x.Status, x.Summary, x.ExecutedAtUtc]).ToList(),
                    "NHẬT KÝ JOB CẬP NHẬT GIÁ HÀNG HÓA (JobCapNhatGiaHangHoa)");

            case "networks":
                var nets = await _db.NetworkTenants.AsNoTracking().OrderByDescending(n => n.CreatedAtUtc).ToListAsync(ct);
                return new VinaExcelSheet("MangLuoiTenant",
                    [new("Network ID"), new("Org ID"), new("Tên mạng lưới / Đại lý"), new("MST"), new("Tỉnh/TP"), new("Gói dịch vụ"), new("Cluster DB"), new("Email Quản trị"), new("Trạng thái")],
                    nets.Select(x => (IReadOnlyList<object?>)[x.NetworkId, x.OrgId, x.NetworkName, x.TaxCode, x.ProvinceCode, x.PackageCode, x.DbShard, x.AdminEmail, x.Status]).ToList(),
                    "MẠNG LƯỚI TENANT ĐẠI LÝ (ToolGenNetWork)");

            case "packages":
                var pkgs = (await _db.LicensePackages.AsNoTracking().ToListAsync(ct))
                    .OrderBy(p => p.MonthlyPrice)
                    .ToList();
                return new VinaExcelSheet("GoiLicenseInos",
                    [new("Mã gói"), new("Tên gói dịch vụ"), new("Phân loại"), new("Chu kỳ"), new("Đơn giá / tháng", VinaExcelFormat.CurrencyVnd), new("Quota Users", VinaExcelFormat.Integer), new("Quota Call/tháng", VinaExcelFormat.Integer), new("Mô tả tính năng")],
                    pkgs.Select(x => (IReadOnlyList<object?>)[x.PackageCode, x.PackageName, x.LicenseType, x.SubscriptionType, x.MonthlyPrice, x.MaxUsers, x.MaxMonthlyCalls, x.Description]).ToList(),
                    "DANH MỤC GÓI LICENSE PORTAL (Inos_Package)");

            case "calls":
                var calls = await _db.CallLogs.AsNoTracking().OrderByDescending(c => c.StartDTime).ToListAsync(ct);
                return new VinaExcelSheet("NhatKyTongDai",
                    [new("Mã cuộc gọi"), new("Chiến dịch"), new("Khách hàng"), new("Số điện thoại"), new("Hướng"), new("Kết quả"), new("Thời lượng (s)", VinaExcelFormat.Integer), new("Agent"), new("Thời điểm")],
                    calls.Select(x => (IReadOnlyList<object?>)[x.CallId, x.CampaignCode, x.CustomerName, x.RemoteNumber, x.CallType, x.State, x.TalkTimeSeconds, x.AgentUserName, x.StartDTime]).ToList(),
                    "NHẬT KÝ TỔNG ĐÀI ĐA KÊNH (Call_Call)");

            case "emails":
                var emails = await _db.EmailBatches.AsNoTracking().OrderByDescending(e => e.SentAtUtc).ToListAsync(ct);
                return new VinaExcelSheet("ChienDichEmail",
                    [new("Mã đợt gửi"), new("Tiêu đề Email"), new("Người nhận", VinaExcelFormat.Integer), new("Đã gửi", VinaExcelFormat.Integer), new("Tỷ lệ mở (%)", VinaExcelFormat.Decimal), new("Người gửi"), new("Trạng thái"), new("Thời điểm gửi")],
                    emails.Select(x => (IReadOnlyList<object?>)[x.BatchCode, x.Subject, x.RecipientCount, x.SentCount, x.OpenRate, x.SenderName, x.Status, x.SentAtUtc]).ToList(),
                    "CHIẾN DỊCH EMAIL HÀNG LOẠT (Email_BatchSendEmail)");

            case "dealers":
            default:
                var dlrs = await _db.MstDealers.AsNoTracking().ToListAsync(ct);
                return new VinaExcelSheet("DaiLy_MstDealer",
                    [new("Mã ĐL"), new("Tên đại lý"), new("Loại"), new("Cấp"), new("Tỉnh/TP"), new("Người đại diện"), new("SĐT"), new("Email"), new("Trạng thái")],
                    dlrs.Select(x => (IReadOnlyList<object?>)[x.DLCode, x.DLName, x.DLType, x.DLLevel, x.ProvinceName, x.DLPresentBy, x.DLPhoneNo, x.DLEmail, x.FlagActive == "1" ? "Hoạt động" : "Ngừng"]).ToList(),
                    "DANH MỤC ĐẠI LÝ TOÀN QUỐC (Mst_Dealer)");
        }
    }

    private async Task<VinaPdfDocumentRequest> BuildPdfRequestAsync(string key, CancellationToken ct)
    {
        if (key == "dashboard")
        {
            var contracts = await _db.DealerContracts.AsNoTracking().ToListAsync(ct);
            var activeBtl = await _db.BtlBulletins.CountAsync(b => b.Status == "Published", ct);
            var activeSubs = await _db.LicenseSubscriptions.CountAsync(s => s.OrderStatus == "Active", ct);
            var dealers = await _db.MstDealers.CountAsync(d => d.FlagActive == "1", ct);
            var totalVal = contracts.Where(c => c.Status != "Cancelled").Sum(c => c.TotalAfterVat);

            return new VinaPdfDocumentRequest
            {
                Title = "BÁO CÁO ĐIỀU HÀNH HỆ SINH THÁI MINIVELOCA",
                Subtitle = "Hợp nhất VinaCore Veloca Core • Veloca.iDealer • VelocaPortal CRM",
                SystemName = "MiniVeloca Enterprise",
                DocumentCode = $"BI-{DateTime.UtcNow.AddHours(7):yyyyMMdd}",
                Landscape = true,
                MetaLines = [$"Tổng số đại lý hoạt động: {dealers}", $"Bản tin kỹ thuật đang mở: {activeBtl}", $"Thuê bao SaaS hiệu lực: {activeSubs}"],
                Kpis =
                [
                    new VinaPdfKpi("Hợp đồng iDealer", $"{contracts.Count} HĐ"),
                    new VinaPdfKpi("Doanh số hợp đồng", $"{totalVal / 1_000_000_000m:N2} tỷ đ"),
                    new VinaPdfKpi("Bản tin kỹ thuật", $"{activeBtl} đang mở"),
                    new VinaPdfKpi("Thuê bao Portal", $"{activeSubs} gói Active")
                ],
                Columns =
                [
                    new VinaPdfColumn("Số hợp đồng", 1.2),
                    new VinaPdfColumn("Đại lý", 0.7),
                    new VinaPdfColumn("Khách hàng", 1.5),
                    new VinaPdfColumn("Dòng xe", 1.6),
                    new VinaPdfColumn("Giá trị sau VAT", 1.1, AlignRight: true),
                    new VinaPdfColumn("Trạng thái", 0.8)
                ],
                Rows = contracts.Select(c => (IReadOnlyList<string>)
                [
                    c.ContractNo, c.DealerCode, c.CustomerName, c.ModelName, $"{c.TotalAfterVat:N0} đ", c.Status
                ]).ToList(),
                SignOff = new VinaPdfSignOff("Người lập báo cáo", "Hệ thống BI MiniVeloca", "Ban Điều Hành", "Giám đốc Kinh doanh & Dịch vụ")
            };
        }

        var sheet = await BuildSingleModuleSheetAsync(key, ct);
        return new VinaPdfDocumentRequest
        {
            Title = sheet.Title ?? $"BÁO CÁO {key.ToUpperInvariant()}",
            Subtitle = "Xuất dữ liệu chuẩn Unicode Tiếng Việt • MiniVeloca Enterprise",
            SystemName = "MiniVeloca Enterprise",
            DocumentCode = $"RPT-{key.ToUpperInvariant()}-{DateTime.UtcNow.AddHours(7):MMdd}",
            Landscape = true,
            Columns = sheet.Columns.Select(c => new VinaPdfColumn(
                c.Header,
                1.0,
                c.Format is VinaExcelFormat.CurrencyVnd or VinaExcelFormat.Integer or VinaExcelFormat.Decimal)).ToList(),
            Rows = sheet.Rows.Select(r => (IReadOnlyList<string>)r.Select(FormatCellForPdf).ToList()).ToList(),
            SignOff = new VinaPdfSignOff("Người lập biểu", "Nhân viên vận hành", "Phê duyệt", "Quản lý Đại lý")
        };
    }

    private static string FormatCellForPdf(object? val) => val switch
    {
        null => string.Empty,
        decimal m => m >= 1000m ? $"{m:N0}" : $"{m:N2}",
        double d => d >= 1000d ? $"{d:N0}" : $"{d:N2}",
        _ => val.ToString() ?? string.Empty
    };

    private static object JsonCellToObject(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString() ?? string.Empty,
        JsonValueKind.Number => el.TryGetInt64(out var l) ? l : el.TryGetDecimal(out var m) ? m : el.ToString(),
        JsonValueKind.True => "Có",
        JsonValueKind.False => "Không",
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        _ => el.ToString()
    };

    private static string JsonCellToString(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString() ?? string.Empty,
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        _ => el.ToString()
    };

    private static string SanitizeSlug(string value)
    {
        var cleaned = new string((value ?? "baocao").Trim().Where(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "baocao" : cleaned;
    }
}
