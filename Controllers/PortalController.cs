using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

[Authorize]
[ApiController]
[Route("api/portal")]
public sealed class PortalController : ControllerBase
{
    private readonly VelocaDbContext _db;

    public PortalController(VelocaDbContext db)
    {
        _db = db;
    }

    // --- Packages & Subscriptions (Inos_Package, Inos_LicOrder, Inos_LicSubscriptions) ---
    [HttpGet("packages")]
    public async Task<IActionResult> GetPackages(CancellationToken ct)
    {
        var list = await _db.LicensePackages.AsNoTracking().ToListAsync(ct);
        return Ok(list.OrderBy(p => p.MonthlyPrice).ToList());
    }

    [HttpPost("packages")]
    public async Task<IActionResult> CreatePackage([FromBody] LicensePackage dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageSubscriptions(User)) return StatusCode(403, new { error = "Chỉ quản lý, kế toán hoặc quản trị được thay đổi gói và thuê bao." });
        if (string.IsNullOrWhiteSpace(dto.PackageCode) || string.IsNullOrWhiteSpace(dto.PackageName))
            return BadRequest(new { error = "Cần Mã và Tên gói thuê bao." });
        dto.Id = Guid.NewGuid().ToString("N");
        _db.LicensePackages.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpGet("subscriptions")]
    public async Task<IActionResult> GetSubscriptions(CancellationToken ct) =>
        Ok(await _db.LicenseSubscriptions.AsNoTracking().Where(s => !VelocaAccess.IsApiClient(User) || s.OrgId == User.FindFirst("org_id")!.Value).OrderByDescending(s => s.StartDate).ToListAsync(ct));

    [HttpPost("subscriptions")]
    public async Task<IActionResult> CreateSubscription([FromBody] LicenseSubscription dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageSubscriptions(User)) return StatusCode(403, new { error = "Chỉ quản lý, kế toán hoặc quản trị được thay đổi gói và thuê bao." });
        if (string.IsNullOrWhiteSpace(dto.DealerName) || string.IsNullOrWhiteSpace(dto.PackageCode))
            return BadRequest(new { error = "Cần Tên đại lý và Mã gói dịch vụ." });
        var pkg = await _db.LicensePackages.AsNoTracking().FirstOrDefaultAsync(p => p.PackageCode == dto.PackageCode, ct);
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.OrderNo)) dto.OrderNo = $"ORD-LIC-{DateTime.UtcNow.AddHours(7):yyyy}-{Random.Shared.Next(100, 999)}";
        if (pkg is not null)
        {
            dto.PackageName = pkg.PackageName;
            dto.QuotaLimit = dto.QuotaLimit > 0 ? dto.QuotaLimit : pkg.MaxUsers;
            if (dto.TotalCost <= 0) dto.TotalCost = pkg.MonthlyPrice * (dto.SubscriptionType == "Yearly" ? 12m : 1m);
        }
        if (string.IsNullOrWhiteSpace(dto.StartDate)) dto.StartDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
        if (string.IsNullOrWhiteSpace(dto.EndDate)) dto.EndDate = DateTime.UtcNow.AddHours(7).AddYears(1).ToString("yyyy-MM-dd");
        _db.LicenseSubscriptions.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("subscriptions/{id}")]
    public async Task<IActionResult> UpdateSubscription(string id, [FromBody] LicenseSubscription dto, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageSubscriptions(User)) return StatusCode(403, new { error = "Chỉ quản lý, kế toán hoặc quản trị được thay đổi gói và thuê bao." });
        var entity = await _db.LicenseSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null) return NotFound();
        entity.DealerName = dto.DealerName;
        entity.PackageCode = dto.PackageCode;
        entity.PackageName = dto.PackageName;
        entity.SubscriptionType = dto.SubscriptionType;
        entity.TotalCost = dto.TotalCost;
        entity.PaymentStatus = dto.PaymentStatus;
        entity.OrderStatus = dto.OrderStatus;
        entity.UsedSeats = dto.UsedSeats;
        entity.QuotaLimit = dto.QuotaLimit;
        entity.EndDate = dto.EndDate;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("subscriptions/{id}/approve")]
    public async Task<IActionResult> ApproveSubscription(string id, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageSubscriptions(User)) return StatusCode(403, new { error = "Chỉ quản lý, kế toán hoặc quản trị được thay đổi gói và thuê bao." });
        var entity = await _db.LicenseSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null) return NotFound();
        if (entity.OrderStatus is "Expired" or "Cancelled") return BadRequest(new { error = $"Thuê bao {entity.OrderNo} đã hết hạn hoặc đã hủy, hãy lập đơn mới." });
        // Duyệt lại đơn đã chạy và đã thu tiền thì trả nguyên trạng, không ghi thêm.
        if (entity.OrderStatus == "Active" && entity.PaymentStatus == "Paid") return Ok(entity);
        entity.OrderStatus = "Active";
        entity.PaymentStatus = "Paid";
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("subscriptions/{id}")]
    public async Task<IActionResult> DeleteSubscription(string id, CancellationToken ct)
    {
        if (!VelocaAccess.CanManageSubscriptions(User)) return StatusCode(403, new { error = "Chỉ quản lý, kế toán hoặc quản trị được thay đổi gói và thuê bao." });
        var entity = await _db.LicenseSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null) return NotFound();
        _db.LicenseSubscriptions.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Omnichannel Campaigns & Calls (Cpn_Campaign, Call_Call) ---
    [HttpGet("campaigns")]
    public async Task<IActionResult> GetCampaigns(CancellationToken ct) =>
        Ok(await _db.OmniCampaigns.AsNoTracking().OrderByDescending(c => c.DTimeStart).ToListAsync(ct));

    [HttpPost("campaigns")]
    public async Task<IActionResult> CreateCampaign([FromBody] OmniCampaign dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CampaignName)) return BadRequest(new { error = "Cần Tên chiến dịch." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.CampaignCode)) dto.CampaignCode = $"CPN-{DateTime.UtcNow.AddHours(7):yyyyMM}-{Random.Shared.Next(100, 999)}";
        _db.OmniCampaigns.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("campaigns/{id}")]
    public async Task<IActionResult> UpdateCampaign(string id, [FromBody] OmniCampaign dto, CancellationToken ct)
    {
        var entity = await _db.OmniCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        entity.CampaignName = dto.CampaignName;
        entity.CampaignTypeName = dto.CampaignTypeName;
        entity.DTimeStart = dto.DTimeStart;
        entity.DTimeEnd = dto.DTimeEnd;
        entity.MaxCall = dto.MaxCall;
        entity.CallRate = dto.CallRate;
        entity.CustomerRate = dto.CustomerRate;
        entity.QtyCustomer = dto.QtyCustomer;
        entity.CampaignStatus = dto.CampaignStatus;
        entity.ListAgentName = dto.ListAgentName;
        entity.CampaignDesc = dto.CampaignDesc;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("campaigns/{id}")]
    public async Task<IActionResult> DeleteCampaign(string id, CancellationToken ct)
    {
        var entity = await _db.OmniCampaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.OmniCampaigns.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("calls")]
    public async Task<IActionResult> GetCalls(CancellationToken ct) =>
        Ok(await _db.CallLogs.AsNoTracking().OrderByDescending(c => c.StartDTime).ToListAsync(ct));

    [HttpPost("calls")]
    public async Task<IActionResult> CreateCall([FromBody] CallLog dto, CancellationToken ct)
    {
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.CallId)) dto.CallId = $"CALL-{DateTime.UtcNow.AddHours(7):yyMMdd}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.StartDTime)) dto.StartDTime = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd HH:mm");
        _db.CallLogs.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    // --- eTickets (ET_Ticket) & Email Batches (Email_BatchSendEmail) ---
    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets(CancellationToken ct) =>
        Ok(await _db.SupportTickets.AsNoTracking().OrderByDescending(t => t.TicketCode).ToListAsync(ct));

    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket([FromBody] SupportTicket dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.TicketName)) return BadRequest(new { error = "Cần Tiêu đề eTicket." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.TicketCode)) dto.TicketCode = $"ET-{DateTime.UtcNow.AddHours(7):yyyy}-{Random.Shared.Next(1000, 9999)}";
        if (string.IsNullOrWhiteSpace(dto.TicketDeadline)) dto.TicketDeadline = DateTime.UtcNow.AddHours(11).ToString("yyyy-MM-dd HH:mm");
        _db.SupportTickets.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("tickets/{id}")]
    public async Task<IActionResult> UpdateTicket(string id, [FromBody] SupportTicket dto, CancellationToken ct)
    {
        var entity = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (entity is null) return NotFound();
        entity.TicketName = dto.TicketName;
        entity.TicketDetail = dto.TicketDetail;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhoneNo = dto.CustomerPhoneNo;
        entity.TicketType = dto.TicketType;
        entity.TicketPriority = dto.TicketPriority;
        entity.TicketStatus = dto.TicketStatus;
        entity.AgentName = dto.AgentName;
        entity.SLALevel = dto.SLALevel;
        entity.TicketWarning = dto.TicketStatus == "Closed" ? "Đã hoàn thành" : dto.TicketWarning;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("tickets/{id}")]
    public async Task<IActionResult> DeleteTicket(string id, CancellationToken ct)
    {
        var entity = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (entity is null) return NotFound();
        _db.SupportTickets.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    [HttpGet("emails")]
    public async Task<IActionResult> GetEmails(CancellationToken ct) =>
        Ok(await _db.EmailBatches.AsNoTracking().OrderByDescending(e => e.SentAtUtc).ToListAsync(ct));

    [HttpPost("emails")]
    public async Task<IActionResult> CreateEmailBatch([FromBody] EmailBatch dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Subject)) return BadRequest(new { error = "Cần Tiêu đề Email Batch." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.BatchCode)) dto.BatchCode = $"EML-{DateTime.UtcNow.AddHours(7):yyyy}-{Random.Shared.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(dto.SentAtUtc)) dto.SentAtUtc = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd HH:mm");
        // shortcut: app chưa có cổng gửi mail nên đợt mới luôn chờ gửi; khi nối cổng thật thì cổng cập nhật số đã gửi.
        dto.Status = "Pending"; dto.SentCount = 0; dto.OpenRate = 0;
        _db.EmailBatches.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpDelete("emails/{id}")]
    public async Task<IActionResult> DeleteEmailBatch(string id, CancellationToken ct)
    {
        var entity = await _db.EmailBatches.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null) return NotFound();
        _db.EmailBatches.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }
}
