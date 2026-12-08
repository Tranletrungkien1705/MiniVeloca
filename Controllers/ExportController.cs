using Microsoft.AspNetCore.Mvc;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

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
}
