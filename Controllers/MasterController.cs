using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Data;
using MiniVeloca.Models;

namespace MiniVeloca.Controllers;

[Authorize]
[ApiController]
[Route("api/master")]
public sealed class MasterController : ControllerBase
{
    private readonly VelocaDbContext _db;

    public MasterController(VelocaDbContext db)
    {
        _db = db;
    }

    // --- Dealers (Mst_Dealer) ---
    [HttpGet("dealers")]
    public async Task<IActionResult> GetDealers(CancellationToken ct) =>
        Ok(await _db.MstDealers.AsNoTracking().OrderBy(d => d.DLCode).ToListAsync(ct));

    [HttpPost("dealers")]
    public async Task<IActionResult> CreateDealer([FromBody] MstDealer dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.DLCode) || string.IsNullOrWhiteSpace(dto.DLName))
            return BadRequest(new { error = "Cần Mã đại lý và Tên đại lý." });
        dto.Id = Guid.NewGuid().ToString("N");
        _db.MstDealers.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("dealers/{id}")]
    public async Task<IActionResult> UpdateDealer(string id, [FromBody] MstDealer dto, CancellationToken ct)
    {
        var entity = await _db.MstDealers.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null) return NotFound();
        entity.DLCode = dto.DLCode;
        entity.DLName = dto.DLName;
        entity.DLType = dto.DLType;
        entity.DLLevel = dto.DLLevel;
        entity.ProvinceName = dto.ProvinceName;
        entity.DLAddress = dto.DLAddress;
        entity.DLPresentBy = dto.DLPresentBy;
        entity.DLGovIDNumber = dto.DLGovIDNumber;
        entity.DLEmail = dto.DLEmail;
        entity.DLPhoneNo = dto.DLPhoneNo;
        entity.FlagActive = dto.FlagActive;
        entity.Remark = dto.Remark;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("dealers/{id}")]
    public async Task<IActionResult> DeleteDealer(string id, CancellationToken ct)
    {
        var entity = await _db.MstDealers.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstDealers.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Customers (Mst_Customer) ---
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct) =>
        Ok(await _db.MstCustomers.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync(ct));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] MstCustomer dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName))
            return BadRequest(new { error = "Cần Tên khách hàng." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.CustomerCode)) dto.CustomerCode = $"KH-{Random.Shared.Next(1000, 9999)}";
        _db.MstCustomers.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("customers/{id}")]
    public async Task<IActionResult> UpdateCustomer(string id, [FromBody] MstCustomer dto, CancellationToken ct)
    {
        var entity = await _db.MstCustomers.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        entity.CustomerCode = dto.CustomerCode;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerType = dto.CustomerType;
        entity.Gender = dto.Gender;
        entity.Phone = dto.Phone;
        entity.Email = dto.Email;
        entity.TaxCode = dto.TaxCode;
        entity.ProvinceName = dto.ProvinceName;
        entity.Address = dto.Address;
        entity.DealerCode = dto.DealerCode;
        entity.FlagActive = dto.FlagActive;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("customers/{id}")]
    public async Task<IActionResult> DeleteCustomer(string id, CancellationToken ct)
    {
        var entity = await _db.MstCustomers.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstCustomers.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Car Models & Specs ---
    [HttpGet("models")]
    public async Task<IActionResult> GetModels(CancellationToken ct) =>
        Ok(await _db.MstCarModels.AsNoTracking().OrderBy(m => m.ModelCode).ToListAsync(ct));

    [HttpPost("models")]
    public async Task<IActionResult> CreateModel([FromBody] MstCarModel dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.ModelCode) || string.IsNullOrWhiteSpace(dto.ModelName))
            return BadRequest(new { error = "Cần Mã và Tên dòng xe." });
        dto.Id = Guid.NewGuid().ToString("N");
        _db.MstCarModels.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("models/{id}")]
    public async Task<IActionResult> UpdateModel(string id, [FromBody] MstCarModel dto, CancellationToken ct)
    {
        var entity = await _db.MstCarModels.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (entity is null) return NotFound();
        entity.ModelCode = dto.ModelCode;
        entity.ModelName = dto.ModelName;
        entity.Segment = dto.Segment;
        entity.EngineSpec = dto.EngineSpec;
        entity.Seats = dto.Seats;
        entity.WarrantyMonths = dto.WarrantyMonths;
        entity.BaseRetailPrice = dto.BaseRetailPrice;
        entity.FlagActive = dto.FlagActive;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("models/{id}")]
    public async Task<IActionResult> DeleteModel(string id, CancellationToken ct)
    {
        var entity = await _db.MstCarModels.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstCarModels.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Product Prices (Mst_PrdPrice) ---
    [HttpGet("prices")]
    public async Task<IActionResult> GetPrices(CancellationToken ct) =>
        Ok(await _db.MstPrdPrices.AsNoTracking().OrderBy(p => p.ProductCode).ToListAsync(ct));

    [HttpPost("prices")]
    public async Task<IActionResult> CreatePrice([FromBody] MstPrdPrice dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.ProductCode) || string.IsNullOrWhiteSpace(dto.ProductName))
            return BadRequest(new { error = "Cần Mã và Tên sản phẩm." });
        dto.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(dto.PrdPriceCode)) dto.PrdPriceCode = "BG-2026-Q2";
        dto.LastSyncAtUtc = DateTimeOffset.UtcNow.ToString("O");
        _db.MstPrdPrices.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("prices/{id}")]
    public async Task<IActionResult> UpdatePrice(string id, [FromBody] MstPrdPrice dto, CancellationToken ct)
    {
        var entity = await _db.MstPrdPrices.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (entity is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(dto.PrdPriceCode)) entity.PrdPriceCode = dto.PrdPriceCode;
        entity.PrdPriceName = dto.PrdPriceName;
        if (!string.IsNullOrWhiteSpace(dto.ProductCode)) entity.ProductCode = dto.ProductCode;
        entity.ProductName = dto.ProductName;
        entity.DealerPrice = dto.DealerPrice;
        entity.RetailPrice = dto.RetailPrice;
        entity.EffDateStart = dto.EffDateStart;
        entity.EffDateEnd = dto.EffDateEnd;
        entity.FlagActive = dto.FlagActive;
        entity.LastSyncAtUtc = DateTimeOffset.UtcNow.ToString("O");
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("prices/{id}")]
    public async Task<IActionResult> DeletePrice(string id, CancellationToken ct)
    {
        var entity = await _db.MstPrdPrices.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstPrdPrices.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Banks / Areas / Engineers (Mst_CatalogEntry) ---
    [HttpGet("catalogs")]
    public async Task<IActionResult> GetCatalogs([FromQuery] string? type, CancellationToken ct)
    {
        var query = _db.MstCatalogEntries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(c => c.CatalogType == type);
        return Ok(await query.OrderBy(c => c.CatalogType).ThenBy(c => c.Code).ToListAsync(ct));
    }

    [HttpPost("catalogs")]
    public async Task<IActionResult> CreateCatalog([FromBody] MstCatalogEntry dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Code) || string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Cần Mã và Tên danh mục." });
        dto.Id = Guid.NewGuid().ToString("N");
        _db.MstCatalogEntries.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("catalogs/{id}")]
    public async Task<IActionResult> UpdateCatalog(string id, [FromBody] MstCatalogEntry dto, CancellationToken ct)
    {
        var entity = await _db.MstCatalogEntries.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        entity.CatalogType = dto.CatalogType;
        entity.Code = dto.Code;
        entity.Name = dto.Name;
        entity.ParentCode = dto.ParentCode;
        entity.Region = dto.Region;
        entity.Phone = dto.Phone;
        entity.Email = dto.Email;
        entity.DetailValue = dto.DetailValue;
        entity.FlagActive = dto.FlagActive;
        entity.Remark = dto.Remark;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("catalogs/{id}")]
    public async Task<IActionResult> DeleteCatalog(string id, CancellationToken ct)
    {
        var entity = await _db.MstCatalogEntries.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstCatalogEntries.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }

    // --- Dynamic Columns (Mst_ColumnConfig) ---
    [HttpGet("columns")]
    public async Task<IActionResult> GetColumns(CancellationToken ct) =>
        Ok(await _db.MstColumnConfigs.AsNoTracking().OrderBy(c => c.TableName).ThenBy(c => c.DisplayOrder).ToListAsync(ct));

    [HttpPost("columns")]
    public async Task<IActionResult> CreateColumn([FromBody] MstColumnConfig dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.TableName) || string.IsNullOrWhiteSpace(dto.ColumnName))
            return BadRequest(new { error = "Cần Tên bảng và Tên cột cấu hình." });
        dto.Id = Guid.NewGuid().ToString("N");
        _db.MstColumnConfigs.Add(dto);
        await _db.SaveChangesAsync(ct);
        return Ok(dto);
    }

    [HttpPut("columns/{id}")]
    public async Task<IActionResult> UpdateColumn(string id, [FromBody] MstColumnConfig dto, CancellationToken ct)
    {
        var entity = await _db.MstColumnConfigs.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        entity.TableName = dto.TableName;
        entity.ColumnName = dto.ColumnName;
        entity.ColumnFormat = dto.ColumnFormat;
        entity.ColumnDesc = dto.ColumnDesc;
        entity.DisplayOrder = dto.DisplayOrder;
        entity.IsVisible = dto.IsVisible;
        entity.FlagActive = dto.FlagActive;
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("columns/{id}")]
    public async Task<IActionResult> DeleteColumn(string id, CancellationToken ct)
    {
        var entity = await _db.MstColumnConfigs.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return NotFound();
        _db.MstColumnConfigs.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(new { deleted = true, id });
    }
}
