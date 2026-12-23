using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

[Authorize]
[ApiController]
[Route("api/idealer")]
public sealed class IDealerController : ControllerBase
{
    private readonly VelocaDbContext _db;
    private readonly VelocaExportService _export;

    public IDealerController(VelocaDbContext db, VelocaExportService export)
    {
        _db = db;
        _export = export;
    }

    // --- Contracts (SSE_Contract) ---
    [HttpGet("contracts")]
    public async Task<IActionResult> GetContracts(CancellationToken ct) =>
        Ok(await _db.DealerContracts.AsNoTracking().OrderByDescending(c => c.ContractDate).ToListAsync(ct));

    [HttpPost("contracts")]
    public async Task<IActionResult> CreateContract([FromBody] DealerContract dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.ModelName))
            return BadRequest(new { error = "Cần Tên khách hàng và Dòng xe." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.ContractNo)) dto.ContractNo = $"HDMB-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.ContractName)) dto.ContractName = $"HĐMB Xe {dto.ModelName}";
        if (string.IsNullOrWhiteSpace(dto.ContractDate)) dto.ContractDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        if (dto.SubTotalBeforeVat <= 0 && dto.TotalAfterVat > 0)
        {
            dto.SubTotalBeforeVat = Math.Round(dto.TotalAfterVat / 1.1m, 0);
            dto.VatAmount = dto.TotalAfterVat - dto.SubTotalBeforeVat;
        }
        _db.DealerContracts.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("contracts/{id}")]
    public async Task<IActionResult> UpdateContract(string id, [FromBody] DealerContract dto, CancellationToken ct)
    {
        var entity = await _db.DealerContracts.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        var totalChanged = dto.TotalAfterVat != entity.TotalAfterVat;
        entity.ContractName = dto.ContractName;
        entity.ContractType = dto.ContractType;
        entity.ContractDate = dto.ContractDate;
        entity.DealerCode = dto.DealerCode;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhone = dto.CustomerPhone;
        entity.ModelName = dto.ModelName;
        entity.ColorExtNameVN = dto.ColorExtNameVN;
        entity.VIN = dto.VIN;
        entity.DepositAmount = dto.DepositAmount;
        if (totalChanged)
        {
            entity.SubTotalBeforeVat = Math.Round(dto.TotalAfterVat / 1.1m, 0);
            entity.VatAmount = dto.TotalAfterVat - entity.SubTotalBeforeVat;
        }
        else
        {
            entity.SubTotalBeforeVat = dto.SubTotalBeforeVat;
            entity.VatAmount = dto.VatAmount;
        }
        entity.TotalAfterVat = dto.TotalAfterVat;
        entity.OtherCost = dto.OtherCost;
        entity.PromoAmount = dto.PromoAmount;
        entity.RegFee = dto.RegFee;
        entity.SalesPerson = dto.SalesPerson;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("contracts/{id}")]
    public async Task<IActionResult> DeleteContract(string id, CancellationToken ct)
    {
        var entity = await _db.DealerContracts.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.DealerContracts.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Sales Invoices (SSE_Invoice) ---
    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken ct) =>
        Ok(await _db.SalesInvoices.AsNoTracking().OrderByDescending(i => i.InvoiceDate).ToListAsync(ct));

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] SalesInvoice dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName)) return BadRequest(new { error = "Cần Tên khách hàng xuất hóa đơn." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.SerialNo)) dto.SerialNo = "1C26TVL";
        if (string.IsNullOrWhiteSpace(dto.InvoiceNo))
        {
            var used = await _db.SalesInvoices.Where(i => i.SerialNo == dto.SerialNo).Select(i => i.InvoiceNo).ToListAsync(ct);
            dto.InvoiceNo = $"{used.Select(n => int.TryParse(n, out var v) ? v : 0).DefaultIfEmpty().Max() + 1:D7}";
        }
        if (string.IsNullOrWhiteSpace(dto.InvoiceDate)) dto.InvoiceDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        if (dto.SubTotal <= 0 && dto.TotalAmount > 0)
        {
            dto.SubTotal = Math.Round(dto.TotalAmount / 1.1m, 0);
            dto.TaxAmount = dto.TotalAmount - dto.SubTotal;
        }
        _db.SalesInvoices.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("invoices/{id}")]
    public async Task<IActionResult> UpdateInvoice(string id, [FromBody] SalesInvoice dto, CancellationToken ct)
    {
        var entity = await _db.SalesInvoices.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        var totalChanged = dto.TotalAmount != entity.TotalAmount;
        entity.SerialNo = dto.SerialNo;
        entity.ContractNo = dto.ContractNo;
        entity.TaxCode = dto.TaxCode;
        entity.CustomerName = dto.CustomerName;
        entity.Qty = dto.Qty;
        if (totalChanged)
        {
            entity.SubTotal = Math.Round(dto.TotalAmount / 1.1m, 0);
            entity.TaxAmount = dto.TotalAmount - entity.SubTotal;
        }
        else
        {
            entity.SubTotal = dto.SubTotal;
            entity.TaxAmount = dto.TaxAmount;
        }
        entity.TotalAmount = dto.TotalAmount;
        entity.Status = dto.Status;
        entity.Description = dto.Description;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("invoices/{id}")]
    public async Task<IActionResult> DeleteInvoice(string id, CancellationToken ct)
    {
        var entity = await _db.SalesInvoices.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        _db.SalesInvoices.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Handover Minutes (Frm_MinutesHandoverCar) ---
    [HttpGet("handovers")]
    public async Task<IActionResult> GetHandovers(CancellationToken ct) =>
        Ok(await _db.HandoverMinutes.AsNoTracking().OrderByDescending(h => h.HandoverDate).ToListAsync(ct));

    [HttpPost("handovers")]
    public async Task<IActionResult> CreateHandover([FromBody] HandoverMinutes dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.ModelName))
            return BadRequest(new { error = "Cần Tên khách hàng và Loại xe bàn giao." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.HandoverNo)) dto.HandoverNo = $"BBBG-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.HandoverDate)) dto.HandoverDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        _db.HandoverMinutes.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("handovers/{id}")]
    public async Task<IActionResult> UpdateHandover(string id, [FromBody] HandoverMinutes dto, CancellationToken ct)
    {
        var entity = await _db.HandoverMinutes.FirstOrDefaultAsync(h => h.Id == id, ct);
        if (entity is null) return NotFound();
        entity.DlrContractNo = dto.DlrContractNo;
        entity.DealerName = dto.DealerName;
        entity.CompanyAddress = dto.CompanyAddress;
        entity.AuthorizeSignCtrName = dto.AuthorizeSignCtrName;
        entity.DealerPhoneNo = dto.DealerPhoneNo;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhoneNo = dto.CustomerPhoneNo;
        entity.CustomerAddress = dto.CustomerAddress;
        entity.ModelName = dto.ModelName;
        entity.ColorExtNameVN = dto.ColorExtNameVN;
        entity.VIN = dto.VIN;
        entity.EngineNo = dto.EngineNo;
        entity.ChecklistJson = string.IsNullOrWhiteSpace(dto.ChecklistJson) ? entity.ChecklistJson : dto.ChecklistJson;
        entity.PromotionalGifts = dto.PromotionalGifts;
        entity.OtherNotes = dto.OtherNotes;
        entity.FlagTestDrive = dto.FlagTestDrive;
        entity.UserAuthorization = dto.UserAuthorization;
        entity.HandoverDate = dto.HandoverDate;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("handovers/{id}")]
    public async Task<IActionResult> DeleteHandover(string id, CancellationToken ct)
    {
        var entity = await _db.HandoverMinutes.FirstOrDefaultAsync(h => h.Id == id, ct);
        if (entity is null) return NotFound();
        _db.HandoverMinutes.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("handovers/{id}/pdf")]
    public async Task<IActionResult> ExportHandoverPdf(string id, CancellationToken ct)
    {
        var item = await _db.HandoverMinutes.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id, ct);
        if (item is null) return NotFound();
        var bytes = _export.GenerateHandoverPdf(item);
        return File(bytes, "application/pdf", $"{item.HandoverNo}.pdf");
    }

    // --- Borrow Commitments (Frm_CommitmentBorrowCar) ---
    [HttpGet("borrows")]
    public async Task<IActionResult> GetBorrows(CancellationToken ct) =>
        Ok(await _db.BorrowCommitments.AsNoTracking().OrderByDescending(b => b.BrFromDate).ToListAsync(ct));

    [HttpPost("borrows")]
    public async Task<IActionResult> CreateBorrow([FromBody] BorrowCommitment dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.VIN))
            return BadRequest(new { error = "Cần Tên khách hàng và Số VIN." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.BorrowNo)) dto.BorrowNo = $"CKMX-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.BrFromDate)) dto.BrFromDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        if (string.IsNullOrWhiteSpace(dto.BrToDate)) dto.BrToDate = DateTime.UtcNow.AddHours(7).AddDays(7).ToString("yyyy-MM-dd");
        _db.BorrowCommitments.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("borrows/{id}")]
    public async Task<IActionResult> UpdateBorrow(string id, [FromBody] BorrowCommitment dto, CancellationToken ct)
    {
        var entity = await _db.BorrowCommitments.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (entity is null) return NotFound();
        entity.DealerName = dto.DealerName;
        entity.CustomerName = dto.CustomerName;
        entity.DlrContractNo = dto.DlrContractNo;
        entity.ModelName = dto.ModelName;
        entity.ColorExtNameVN = dto.ColorExtNameVN;
        entity.UnitPrice = dto.UnitPrice;
        entity.TotalPmtVal = dto.TotalPmtVal;
        entity.VIN = dto.VIN;
        entity.BrReason = dto.BrReason;
        entity.BrFromDate = dto.BrFromDate;
        entity.BrToDate = dto.BrToDate;
        entity.SalesAdvisor = dto.SalesAdvisor;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("borrows/{id}")]
    public async Task<IActionResult> DeleteBorrow(string id, CancellationToken ct)
    {
        var entity = await _db.BorrowCommitments.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (entity is null) return NotFound();
        _db.BorrowCommitments.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("borrows/{id}/pdf")]
    public async Task<IActionResult> ExportBorrowPdf(string id, CancellationToken ct)
    {
        var item = await _db.BorrowCommitments.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (item is null) return NotFound();
        var bytes = _export.GenerateBorrowPdf(item);
        return File(bytes, "application/pdf", $"{item.BorrowNo}.pdf");
    }

    // --- Cancellation Minutes (Frm_CancellationContract) ---
    [HttpGet("cancellations")]
    public async Task<IActionResult> GetCancellations(CancellationToken ct) =>
        Ok(await _db.CancellationMinutes.AsNoTracking().OrderByDescending(c => c.CancelDate).ToListAsync(ct));

    [HttpPost("cancellations")]
    public async Task<IActionResult> CreateCancellation([FromBody] CancellationMinutes dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.DlrContractNo))
            return BadRequest(new { error = "Cần Tên khách hàng và Số hợp đồng hủy." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.CancelCtrNo)) dto.CancelCtrNo = $"BBHH-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.CancelDate)) dto.CancelDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        _db.CancellationMinutes.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("cancellations/{id}")]
    public async Task<IActionResult> UpdateCancellation(string id, [FromBody] CancellationMinutes dto, CancellationToken ct)
    {
        var entity = await _db.CancellationMinutes.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        entity.CancelCtrTypeName = dto.CancelCtrTypeName;
        entity.DealerName = dto.DealerName;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhoneNo = dto.CustomerPhoneNo;
        entity.DlrContractNo = dto.DlrContractNo;
        entity.ModelName = dto.ModelName;
        entity.UnitPrice = dto.UnitPrice;
        entity.CancelReason = dto.CancelReason;
        entity.TotalPmtVal = dto.TotalPmtVal;
        entity.DepositRefundVal = dto.DepositRefundVal;
        entity.BankAccountNo = dto.BankAccountNo;
        entity.BankName = dto.BankName;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("cancellations/{id}")]
    public async Task<IActionResult> DeleteCancellation(string id, CancellationToken ct)
    {
        var entity = await _db.CancellationMinutes.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.CancellationMinutes.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("cancellations/{id}/pdf")]
    public async Task<IActionResult> ExportCancellationPdf(string id, CancellationToken ct)
    {
        var item = await _db.CancellationMinutes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (item is null) return NotFound();
        var bytes = _export.GenerateCancellationPdf(item);
        return File(bytes, "application/pdf", $"{item.CancelCtrNo}.pdf");
    }

    // --- Warehouse Inbound QR/Lot/Serial (InvF_InventoryIn) ---
    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventory(CancellationToken ct) =>
        Ok(await _db.InventoryInbounds.AsNoTracking().OrderByDescending(i => i.InboundDate).ToListAsync(ct));

    [HttpPost("inventory")]
    public async Task<IActionResult> CreateInventory([FromBody] InventoryInbound dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.ProductCode) || string.IsNullOrWhiteSpace(dto.ProductName))
            return BadRequest(new { error = "Cần Mã và Tên sản phẩm nhập kho." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.InvInNo)) dto.InvInNo = $"PNK-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.QRCode)) dto.QRCode = $"QR-{dto.ProductCode}-{Random.Shared.Next(1000, 9999)}";
        if (string.IsNullOrWhiteSpace(dto.InboundDate)) dto.InboundDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        dto.ValInAfterDesc = Math.Max(0m, dto.Qty * dto.UnitPriceIn - dto.DiscountVal);
        _db.InventoryInbounds.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("inventory/{id}")]
    public async Task<IActionResult> UpdateInventory(string id, [FromBody] InventoryInbound dto, CancellationToken ct)
    {
        var entity = await _db.InventoryInbounds.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        entity.InvCodeInActual = dto.InvCodeInActual;
        entity.InvName = dto.InvName;
        entity.ProductCode = dto.ProductCode;
        entity.ProductName = dto.ProductName;
        entity.Qty = dto.Qty;
        entity.UnitPriceIn = dto.UnitPriceIn;
        entity.DiscountVal = dto.DiscountVal;
        entity.ValInAfterDesc = Math.Max(0m, dto.Qty * dto.UnitPriceIn - dto.DiscountVal);
        entity.QRCode = dto.QRCode;
        entity.BoxNo = dto.BoxNo;
        entity.CanNo = dto.CanNo;
        entity.ProductLotNo = dto.ProductLotNo;
        entity.SerialNo = dto.SerialNo;
        entity.UserKCS = dto.UserKCS;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("inventory/{id}")]
    public async Task<IActionResult> DeleteInventory(string id, CancellationToken ct)
    {
        var entity = await _db.InventoryInbounds.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        _db.InventoryInbounds.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("/api/v1/pdi/checklist")]
    public async Task<IActionResult> GetPdiChecklists(CancellationToken ct)
    {
        var items = await _db.HandoverMinutes.AsNoTracking()
            .OrderByDescending(h => h.HandoverDate)
            .Take(100)
            .Select(h => new
            {
                h.Id,
                h.HandoverNo,
                h.VIN,
                h.DlrContractNo,
                h.CustomerName,
                h.ModelName,
                h.HandoverDate,
                h.FlagTestDrive,
                h.ChecklistJson,
                h.Status
            })
            .ToListAsync(ct);
        return Ok(new { total = items.Count, items });
    }

    [HttpGet("/api/v1/vin/{vin}/lifecycle")]
    public async Task<IActionResult> GetVinLifecycle(string vin, CancellationToken ct)
    {
        var target = (vin ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(target)) return BadRequest(new { error = "Cần mã số khung VIN." });

        var contracts = await _db.DealerContracts.AsNoTracking().Where(c => c.VIN == target).ToListAsync(ct);
        var handovers = await _db.HandoverMinutes.AsNoTracking().Where(h => h.VIN == target).ToListAsync(ct);
        var borrows = await _db.BorrowCommitments.AsNoTracking().Where(b => b.VIN == target).ToListAsync(ct);
        var contractNos = contracts.Select(c => c.ContractNo)
            .Concat(handovers.Select(h => h.DlrContractNo))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();
        var invoices = contractNos.Count > 0
            ? await _db.SalesInvoices.AsNoTracking().Where(i => contractNos.Contains(i.ContractNo)).ToListAsync(ct)
            : new List<SalesInvoice>();
        return Ok(new { vin = target, contracts, invoices, handovers, borrows });
    }
}
