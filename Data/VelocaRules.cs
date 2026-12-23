using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Models;

namespace MiniVeloca.Data;

public sealed class VelocaRuleException(string message) : InvalidOperationException(message);

/// <summary>Trả lỗi nghiệp vụ thành 400 kèm câu tiếng Việt, thay vì 500.</summary>
public sealed class VelocaRuleFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not VelocaRuleException ex) return;
        context.Result = new BadRequestObjectResult(new { error = ex.Message });
        context.ExceptionHandled = true;
    }
}

/// <summary>Luật tiền và trạng thái chứng từ. Gọi ở SaveChanges nên màn hình, API và trợ lý AI đều đi qua một chỗ.</summary>
public static class VelocaRules
{
    private static VelocaRuleException Fail(string message) => new(message);

    private static void Need(bool ok, string message)
    {
        if (!ok) throw Fail(message);
    }

    private static void OneOf(string value, string what, params string[] allowed) =>
        Need(allowed.Contains(value), $"{what} không hợp lệ: {value}.");

    private static void Ordered(string from, string to, string what)
    {
        if (DateTime.TryParse(from, out var a) && DateTime.TryParse(to, out var b)) Need(a <= b, $"{what}: ngày kết thúc phải sau ngày bắt đầu.");
    }

    public static async Task CheckAsync(VelocaDbContext db, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList())
        {
            var gone = entry.State == EntityState.Deleted;
            var fresh = entry.State == EntityState.Added;
            string Was(string property) => fresh ? string.Empty : entry.Property(property).OriginalValue as string ?? string.Empty;
            switch (entry.Entity)
            {
                case DealerContract c when gone:
                    Need(c.Status != "Delivered", $"Hợp đồng {c.ContractNo} đã giao xe, không xóa được.");
                    Need(!await db.SalesInvoices.AnyAsync(i => i.ContractNo == c.ContractNo, ct) && !await db.HandoverMinutes.AnyAsync(h => h.DlrContractNo == c.ContractNo, ct),
                        $"Hợp đồng {c.ContractNo} đã có hóa đơn hoặc biên bản bàn giao. Hãy lập biên bản hủy.");
                    break;
                case DealerContract c:
                    OneOf(c.Status, "Trạng thái hợp đồng", "Draft", "Signed", "Delivered", "Cancelled");
                    Need(c.TotalAfterVat >= 0 && c.DepositAmount >= 0 && c.SubTotalBeforeVat >= 0 && c.VatAmount >= 0 && c.PromoAmount >= 0 && c.OtherCost >= 0 && c.RegFee >= 0, "Số tiền trên hợp đồng không được âm.");
                    Need(c.TotalAfterVat == 0 || c.DepositAmount <= c.TotalAfterVat, "Tiền cọc không được lớn hơn giá trị hợp đồng.");
                    Need(Was(nameof(c.Status)) != "Cancelled" || c.Status == "Cancelled", $"Hợp đồng {c.ContractNo} đã hủy, không mở lại được.");
                    Need(Was(nameof(c.Status)) != "Delivered" || c.Status == "Delivered", $"Hợp đồng {c.ContractNo} đã giao xe, không đổi trạng thái được.");
                    if (fresh) Need(!await db.DealerContracts.AnyAsync(x => x.ContractNo == c.ContractNo, ct), $"Số hợp đồng {c.ContractNo} đã tồn tại.");
                    if (c.Status != "Cancelled" && !string.IsNullOrWhiteSpace(c.VIN) && c.VIN != Was(nameof(c.VIN)))
                    {
                        var other = await db.DealerContracts.Where(x => x.VIN == c.VIN && x.Id != c.Id && x.Status != "Cancelled").Select(x => x.ContractNo).FirstOrDefaultAsync(ct);
                        Need(other is null, $"Xe {c.VIN} đã nằm trong hợp đồng {other}.");
                    }
                    break;
                case SalesInvoice i when gone:
                    throw Fail($"Hóa đơn {i.InvoiceNo} đã lập, chỉ được chuyển sang Đã hủy.");
                case SalesInvoice i:
                    OneOf(i.Status, "Trạng thái hóa đơn", "Issued", "Paid", "Cancelled");
                    Need(i.TotalAmount >= 0 && i.SubTotal >= 0 && i.TaxAmount >= 0 && i.Qty > 0, "Số lượng phải lớn hơn 0 và số tiền hóa đơn không được âm.");
                    Need(Was(nameof(i.Status)) != "Cancelled" || i.Status == "Cancelled", $"Hóa đơn {i.InvoiceNo} đã hủy, không mở lại được.");
                    if (fresh) Need(!await db.SalesInvoices.AnyAsync(x => x.SerialNo == i.SerialNo && x.InvoiceNo == i.InvoiceNo, ct), $"Hóa đơn {i.SerialNo}-{i.InvoiceNo} đã tồn tại.");
                    if (i.Status != "Cancelled" && await db.DealerContracts.AsNoTracking().FirstOrDefaultAsync(x => x.ContractNo == i.ContractNo, ct) is { } contract)
                    {
                        if (fresh) Need(contract.Status != "Cancelled", $"Hợp đồng {contract.ContractNo} đã hủy, không lập hóa đơn được.");
                        var billed = (await db.SalesInvoices.Where(x => x.ContractNo == i.ContractNo && x.Id != i.Id && x.Status != "Cancelled").Select(x => x.TotalAmount).ToListAsync(ct)).Sum();
                        Need(contract.TotalAfterVat <= 0 || billed + i.TotalAmount <= contract.TotalAfterVat, $"Tổng hóa đơn vượt giá trị hợp đồng {contract.ContractNo}. Còn được lập {Math.Max(0, contract.TotalAfterVat - billed):N0} đồng.");
                    }
                    break;
                case HandoverMinutes h when !gone:
                    if (fresh)
                    {
                        Need(!await db.DealerContracts.AnyAsync(x => x.ContractNo == h.DlrContractNo && x.Status == "Cancelled", ct), $"Hợp đồng {h.DlrContractNo} đã hủy, không bàn giao được.");
                        Need(string.IsNullOrWhiteSpace(h.VIN) || !await db.HandoverMinutes.AnyAsync(x => x.VIN == h.VIN && x.DlrContractNo == h.DlrContractNo && x.Status != "Cancelled", ct), $"Xe {h.VIN} đã có biên bản bàn giao cho hợp đồng này.");
                    }
                    break;
                case BorrowCommitment b when !gone:
                    Ordered(b.BrFromDate, b.BrToDate, "Thời hạn mượn xe");
                    Need(b.UnitPrice >= 0 && b.TotalPmtVal >= 0, "Số tiền trên cam kết mượn xe không được âm.");
                    if (b.Status == "Active" && Was(nameof(b.Status)) != "Active")
                    {
                        var other = await db.BorrowCommitments.Where(x => x.VIN == b.VIN && x.Id != b.Id && x.Status != "Returned").Select(x => x.BorrowNo).FirstOrDefaultAsync(ct);
                        Need(other is null, $"Xe {b.VIN} đang được mượn theo {other}.");
                    }
                    break;
                case CancellationMinutes m when !gone:
                    Need(m.DepositRefundVal >= 0 && m.TotalPmtVal >= 0 && m.UnitPrice >= 0, "Số tiền trên biên bản hủy không được âm.");
                    Need(m.TotalPmtVal == 0 || m.DepositRefundVal <= m.TotalPmtVal, "Tiền hoàn không được lớn hơn số tiền khách đã trả.");
                    if (await db.DealerContracts.FirstOrDefaultAsync(x => x.ContractNo == m.DlrContractNo, ct) is { } target)
                    {
                        if (fresh)
                        {
                            Need(target.Status != "Delivered", $"Hợp đồng {target.ContractNo} đã giao xe, không hủy được.");
                            Need(!await db.CancellationMinutes.AnyAsync(x => x.DlrContractNo == m.DlrContractNo && x.Status != "Rejected", ct), $"Hợp đồng {target.ContractNo} đã có biên bản hủy.");
                        }
                        if (m.Status == "Approved" && target.Status is "Draft" or "Signed") target.Status = "Cancelled";
                    }
                    break;
                case InventoryInbound n when !gone:
                    Need(n.Qty > 0 && n.UnitPriceIn >= 0 && n.DiscountVal >= 0 && n.DiscountVal <= n.Qty * n.UnitPriceIn, "Phiếu nhập cần số lượng lớn hơn 0, đơn giá không âm và chiết khấu không vượt tiền hàng.");
                    break;
                case DealerDiscountRule d when !gone:
                    Need(d.DiscountRate is >= 0 and <= 100 && d.DiscountAmount >= 0, "Chiết khấu phải từ 0 đến 100% và không âm.");
                    Ordered(d.EffDateStart, d.EffDateEnd, "Hiệu lực chiết khấu");
                    break;
                case CarInsurance r when !gone:
                    Need(r.PremiumAmount >= 0, "Phí bảo hiểm không được âm.");
                    Ordered(r.InsStartDate, r.InsEndDate, "Thời hạn bảo hiểm");
                    break;
                case CarGuaranteeClaim g when !gone:
                    Need(g.ClaimAmount >= 0, "Chi phí bảo hành không được âm.");
                    Need(Was(nameof(g.ClaimStatus)) != "Completed" || g.ClaimStatus == "Completed", $"Yêu cầu {g.CarGrtNo} đã hoàn tất, không mở lại được.");
                    break;
                case LicenseSubscription s when !gone:
                    Need(s.TotalCost >= 0 && s.UsedSeats >= 0 && s.QuotaLimit >= 0, "Giá và số người dùng của thuê bao không được âm.");
                    Ordered(s.StartDate, s.EndDate, "Thời hạn thuê bao");
                    break;
                case NetworkTenant t when fresh:
                    Need(!await db.NetworkTenants.AnyAsync(x => x.OrgId == t.OrgId || x.NetworkId == t.NetworkId, ct), $"Mã đơn vị {t.OrgId} hoặc mã mạng {t.NetworkId} đã được cấp.");
                    break;
            }
        }
    }
}
