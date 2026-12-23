using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

public sealed class UpdateBulletinDto
{
    public string? BulletinNoUser { get; set; }
    public string? Title { get; set; }
    public string? BulletinType { get; set; }
    public string? DateExpired { get; set; }
    public string? Status { get; set; }
    public string? Remark { get; set; }
    public string? FileNameAttachment { get; set; }
    public string? VinListJson { get; set; }
    public string? PartListJson { get; set; }
}

[ApiController]
[Route("api/skycic")]
public sealed class SkycicController : ControllerBase
{
    private readonly VelocaDbContext _db;
    private readonly VelocaOperationsService _ops;

    public SkycicController(VelocaDbContext db, VelocaOperationsService ops)
    {
        _db = db;
        _ops = ops;
    }

    // --- Technical Bulletins (Btl_Bulletin, Btl_Bulletin_VIN, Btl_BulletinPart) ---
    [HttpGet("bulletins")]
    public async Task<IActionResult> GetBulletins([FromQuery] string? q, [FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.BtlBulletins.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(b => b.Status == status);
        var items = await query.OrderByDescending(b => b.UpdatedAtUtc).ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            items = items.Where(b =>
                b.BulletinNo.Contains(term, StringComparison.OrdinalIgnoreCase)
                || b.BulletinNoUser.Contains(term, StringComparison.OrdinalIgnoreCase)
                || b.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || b.VinListJson.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return Ok(items);
    }

    [HttpPost("bulletins")]
    public async Task<IActionResult> CreateBulletin([FromBody] BtlBulletin dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return BadRequest(new { error = "Cần tiêu đề bản tin kỹ thuật." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.BulletinNo)) dto.BulletinNo = $"BTL-{DateTime.UtcNow.AddHours(7):yyyy}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.BulletinNoUser)) dto.BulletinNoUser = dto.BulletinNo;
        dto.UpdatedAtUtc = DateTimeOffset.UtcNow.ToString("O");
        _db.BtlBulletins.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("bulletins/{id}")]
    public async Task<IActionResult> UpdateBulletin(string id, [FromBody] UpdateBulletinDto dto, CancellationToken ct)
    {
        var entity = await _db.BtlBulletins.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (entity is null) return NotFound();
        if (dto.BulletinNoUser is not null) entity.BulletinNoUser = dto.BulletinNoUser;
        if (dto.Title is not null) entity.Title = dto.Title;
        if (dto.BulletinType is not null) entity.BulletinType = dto.BulletinType;
        if (dto.DateExpired is not null) entity.DateExpired = dto.DateExpired;
        if (dto.Status is not null) entity.Status = dto.Status;
        if (dto.Remark is not null) entity.Remark = dto.Remark;
        if (dto.FileNameAttachment is not null) entity.FileNameAttachment = dto.FileNameAttachment;
        if (dto.VinListJson is not null)
        {
            entity.VinListJson = dto.VinListJson;
            entity.VinCount = CountJsonArray(dto.VinListJson);
        }
        if (dto.PartListJson is not null)
        {
            entity.PartListJson = dto.PartListJson;
            entity.PartCount = CountJsonArray(dto.PartListJson);
        }
        entity.UpdatedAtUtc = DateTimeOffset.UtcNow.ToString("O");
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("bulletins/{id}")]
    public async Task<IActionResult> DeleteBulletin(string id, CancellationToken ct)
    {
        var entity = await _db.BtlBulletins.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (entity is null) return NotFound();
        _db.BtlBulletins.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Car Insurance (Car_CarInsurance) ---
    [HttpGet("insurances")]
    public async Task<IActionResult> GetInsurances(CancellationToken ct) =>
        Ok(await _db.CarInsurances.AsNoTracking().OrderBy(i => i.InsEndDate).ToListAsync(ct));

    [HttpPost("insurances")]
    public async Task<IActionResult> CreateInsurance([FromBody] CarInsurance dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.PlateNo) && string.IsNullOrWhiteSpace(dto.VIN))
            return BadRequest(new { error = "Cần Biển số hoặc Số khung VIN." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.InsContractNo)) dto.InsContractNo = $"BH-{DateTime.UtcNow.AddHours(7):yyyyMMdd}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.PlateNoSys)) dto.PlateNoSys = (dto.PlateNo ?? string.Empty).Replace("-", "").Replace(".", "");
        _db.CarInsurances.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("insurances/{id}")]
    public async Task<IActionResult> UpdateInsurance(string id, [FromBody] CarInsurance dto, CancellationToken ct)
    {
        var entity = await _db.CarInsurances.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        entity.InsContractNo = dto.InsContractNo;
        entity.PlateNo = dto.PlateNo;
        entity.VIN = dto.VIN;
        entity.ProductGrpCode = dto.ProductGrpCode;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhone = dto.CustomerPhone;
        entity.InsCode = dto.InsCode;
        entity.InsName = dto.InsName;
        entity.InsStartDate = dto.InsStartDate;
        entity.InsEndDate = dto.InsEndDate;
        entity.PremiumAmount = dto.PremiumAmount;
        entity.ContactStatus = dto.ContactStatus;
        entity.RenewalStatus = dto.RenewalStatus;
        entity.FlagActive = dto.FlagActive;
        entity.Remark = dto.Remark;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("insurances/{id}/renew")]
    public async Task<IActionResult> RenewInsurance(string id, CancellationToken ct)
    {
        var entity = await _db.CarInsurances.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        var today = DateTime.UtcNow.AddHours(7).Date;
        if (DateTime.TryParse(entity.InsEndDate, out var endDt))
        {
            // Bấm hai lần không được cộng hai năm: chỉ gia hạn khi hợp đồng còn dưới 90 ngày.
            if (endDt > today.AddDays(90) && entity.RenewalStatus == "1")
                return BadRequest(new { error = $"Bảo hiểm {entity.InsContractNo} còn hiệu lực đến {endDt:dd/MM/yyyy}, chưa cần gia hạn." });
            entity.InsStartDate = endDt.ToString("yyyy-MM-dd");
            entity.InsEndDate = endDt.AddYears(1).ToString("yyyy-MM-dd");
        }
        entity.ContactStatus = "ALREADY";
        entity.RenewalStatus = "1";
        entity.FlagActive = "1";
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("insurances/{id}")]
    public async Task<IActionResult> DeleteInsurance(string id, CancellationToken ct)
    {
        var entity = await _db.CarInsurances.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (entity is null) return NotFound();
        _db.CarInsurances.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Car Guarantee Claims (Car_GuaranteeDtl) ---
    [HttpGet("guarantees")]
    public async Task<IActionResult> GetGuarantees(CancellationToken ct) =>
        Ok(await _db.CarGuaranteeClaims.AsNoTracking().OrderByDescending(g => g.CreatedAtUtc).ToListAsync(ct));

    [HttpPost("guarantees")]
    public async Task<IActionResult> CreateGuarantee([FromBody] CarGuaranteeClaim dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.VIN)) return BadRequest(new { error = "Cần Số khung VIN." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.CarGrtNo)) dto.CarGrtNo = $"GRT-{DateTime.UtcNow.AddHours(7):yyyy}-{Random.Shared.Next(1000, 9999)}";
        dto.CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O");
        _db.CarGuaranteeClaims.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("guarantees/{id}")]
    public async Task<IActionResult> UpdateGuarantee(string id, [FromBody] CarGuaranteeClaim dto, CancellationToken ct)
    {
        var entity = await _db.CarGuaranteeClaims.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (entity is null) return NotFound();
        entity.PlateNo = dto.PlateNo;
        entity.VIN = dto.VIN;
        entity.ProductGrpCode = dto.ProductGrpCode;
        entity.ProductCode = dto.ProductCode;
        entity.DealerCode = dto.DealerCode;
        entity.IssueDesc = dto.IssueDesc;
        entity.ClaimAmount = dto.ClaimAmount;
        entity.ClaimStatus = dto.ClaimStatus;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("guarantees/{id}")]
    public async Task<IActionResult> DeleteGuarantee(string id, CancellationToken ct)
    {
        var entity = await _db.CarGuaranteeClaims.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (entity is null) return NotFound();
        _db.CarGuaranteeClaims.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Dealer Discounts (MapDealerDiscount) ---
    [HttpGet("discounts")]
    public async Task<IActionResult> GetDiscounts(CancellationToken ct) =>
        Ok(await _db.DealerDiscounts.AsNoTracking().OrderBy(d => d.DiscountCode).ToListAsync(ct));

    [HttpPost("discounts")]
    public async Task<IActionResult> CreateDiscount([FromBody] DealerDiscountRule dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.DealerCode)) return BadRequest(new { error = "Cần Mã đại lý." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.DiscountCode)) dto.DiscountCode = $"CK-{dto.DealerCode}-{Random.Shared.Next(100, 999)}";
        _db.DealerDiscounts.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("discounts/{id}")]
    public async Task<IActionResult> UpdateDiscount(string id, [FromBody] DealerDiscountRule dto, CancellationToken ct)
    {
        var entity = await _db.DealerDiscounts.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null) return NotFound();
        entity.DealerCode = dto.DealerCode;
        entity.DealerName = dto.DealerName;
        entity.ModelCode = dto.ModelCode;
        entity.DiscountType = dto.DiscountType;
        entity.DiscountRate = dto.DiscountRate;
        entity.DiscountAmount = dto.DiscountAmount;
        entity.EffDateStart = dto.EffDateStart;
        entity.EffDateEnd = dto.EffDateEnd;
        entity.FlagActive = dto.FlagActive;
        entity.Remark = dto.Remark;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("discounts/{id}")]
    public async Task<IActionResult> DeleteDiscount(string id, CancellationToken ct)
    {
        var entity = await _db.DealerDiscounts.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null) return NotFound();
        _db.DealerDiscounts.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Price Update Job (JobCapNhatGiaHangHoa) ---
    [HttpGet("price-sync/logs")]
    public async Task<IActionResult> GetPriceSyncLogs(CancellationToken ct) =>
        Ok(await _db.PriceSyncJobRuns.AsNoTracking().OrderByDescending(j => j.ExecutedAtUtc).Take(30).ToListAsync(ct));

    [HttpPost("price-sync/run")]
    public async Task<IActionResult> RunPriceSync(CancellationToken ct)
    {
        var actor = User.FindFirst("email")?.Value ?? User.Identity?.Name ?? "Manual Trigger";
        var run = await _ops.RunPriceSyncJobAsync(actor, ct);
        return Ok(run);
    }

    // --- Tenant Provisioning (ToolGenNetWork) ---
    [HttpGet("networks")]
    public async Task<IActionResult> GetNetworks(CancellationToken ct) =>
        Ok(await _db.NetworkTenants.AsNoTracking().Where(n => !VelocaAccess.IsApiClient(User) || n.OrgId == User.FindFirst("org_id")!.Value).OrderByDescending(n => n.CreatedAtUtc).ToListAsync(ct));

    [HttpPost("networks")]
    public async Task<IActionResult> ProvisionNetwork([FromBody] NetworkTenant dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageNetworks(User)) return StatusCode(403, new { error = "Chỉ quản trị hệ thống được cấp hoặc sửa đơn vị." });
        if (string.IsNullOrWhiteSpace(dto.NetworkName)) return BadRequest(new { error = "Cần Tên mạng lưới / Đại lý." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.NetworkId)) dto.NetworkId = $"NET-{Random.Shared.Next(701100, 799999)}";
        if (string.IsNullOrWhiteSpace(dto.OrgId)) dto.OrgId = $"ORG-{Random.Shared.Next(1000, 9999)}";
        if (string.IsNullOrWhiteSpace(dto.DbShard)) dto.DbShard = "miniveloca-pg-02";
        dto.Status = "Active";
        dto.CreatedAtUtc = DateTimeOffset.UtcNow.ToString("O");
        _db.NetworkTenants.Add(dto);

        // Also provision starter subscription when creating a new tenant via ToolGenNetWork
        var pkg = await _db.LicensePackages.AsNoTracking().FirstOrDefaultAsync(p => p.PackageCode == dto.PackageCode, ct)
            ?? await _db.LicensePackages.AsNoTracking().FirstOrDefaultAsync(ct);
        if (pkg is not null)
        {
            _db.LicenseSubscriptions.Add(new LicenseSubscription
            {
                OrderNo = $"ORD-NET-{Random.Shared.Next(1000, 9999)}",
                OrgId = dto.OrgId,
                DealerName = dto.NetworkName,
                PackageCode = pkg.PackageCode,
                PackageName = pkg.PackageName,
                SubscriptionType = pkg.SubscriptionType,
                TotalCost = pkg.MonthlyPrice * 12m,
                PaymentStatus = "Paid",
                OrderStatus = "Active",
                StartDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd"),
                EndDate = DateTime.UtcNow.AddHours(7).AddYears(1).ToString("yyyy-MM-dd"),
                UsedSeats = 1,
                QuotaLimit = pkg.MaxUsers
            });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("networks/{id}")]
    public async Task<IActionResult> UpdateNetwork(string id, [FromBody] NetworkTenant dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageNetworks(User)) return StatusCode(403, new { error = "Chỉ quản trị hệ thống được cấp hoặc sửa đơn vị." });
        var entity = await _db.NetworkTenants.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (entity is null) return NotFound();
        entity.NetworkName = dto.NetworkName;
        entity.TaxCode = dto.TaxCode;
        entity.ProvinceCode = dto.ProvinceCode;
        entity.PackageCode = dto.PackageCode;
        entity.AdminEmail = dto.AdminEmail;
        entity.Status = dto.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("networks/{id}")]
    public async Task<IActionResult> DeleteNetwork(string id, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageNetworks(User)) return StatusCode(403, new { error = "Chỉ quản trị hệ thống được cấp hoặc sửa đơn vị." });
        var entity = await _db.NetworkTenants.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (entity is null) return NotFound();
        _db.NetworkTenants.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    private static int CountJsonArray(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement.GetArrayLength() : 0;
        }
        catch { return 0; }
    }
}
