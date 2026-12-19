using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniVeloca.Services;

namespace MiniVeloca.Controllers;

[Authorize]
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly VelocaOperationsService _ops;

    public DashboardController(VelocaOperationsService ops)
    {
        _ops = ops;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
    {
        var summary = await _ops.BuildDashboardSummaryAsync(ct);
        return Ok(summary);
    }
}
