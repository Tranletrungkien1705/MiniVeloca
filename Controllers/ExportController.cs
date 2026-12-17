using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

[Authorize]
[ApiController]
[Route("api/export")]
public sealed class ExportController : ControllerBase
{
    private readonly VelocaExportService _export;

    public ExportController(VelocaExportService export)
    {
        _export = export;
    }

    [HttpGet("excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] string? module, CancellationToken ct)
    {
        var (bytes, fileName) = await _export.ExportExcelAsync(module, ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> ExportPdf([FromQuery] string? module, CancellationToken ct)
    {
        var (bytes, fileName) = await _export.ExportPdfAsync(module, ct);
        return File(bytes, "application/pdf", fileName);
    }

    [HttpPost("table.xlsx")]
    [HttpPost("/api/v1/export/table.xlsx")]
    public IActionResult ExportTableExcel([FromBody] ExportTableRequest req)
    {
        if (req?.Columns is null || req.Columns.Count == 0)
        {
            return BadRequest(new { error = "Cần danh sách Columns để xuất Excel." });
        }

        var bytes = _export.ExportTableExcel(req);
        var fileName = NormalizeFileName(req.FileName, "du-lieu-miniveloca", ".xlsx");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpPost("table.pdf")]
    [HttpPost("/api/v1/export/table.pdf")]
    public IActionResult ExportTablePdf([FromBody] ExportTableRequest req)
    {
        if (req?.Columns is null || req.Columns.Count == 0)
        {
            return BadRequest(new { error = "Cần danh sách Columns để xuất PDF." });
        }

        var bytes = _export.ExportTablePdf(req);
        var fileName = NormalizeFileName(req.FileName, "du-lieu-miniveloca", ".pdf");
        return File(bytes, "application/pdf", fileName);
    }

    private static string NormalizeFileName(string? raw, string fallbackBase, string ext)
    {
        var baseName = new string((raw ?? fallbackBase)
            .Replace(".xlsx", "", StringComparison.OrdinalIgnoreCase)
            .Replace(".pdf", "", StringComparison.OrdinalIgnoreCase)
            .Trim()
            .Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-')
            .ToArray())
            .Trim('-');
        if (string.IsNullOrWhiteSpace(baseName))
        {
            baseName = fallbackBase;
        }
        return $"{baseName}{ext}";
    }
}
