using Microsoft.AspNetCore.Mvc;
using SemiTest.Infrastructure.Persistence;

namespace SemiTest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly ReportQueries _reportQueries;

    public ReportsController(ReportQueries reportQueries)
    {
        _reportQueries = reportQueries;
    }

    [HttpGet("yield")]
    public async Task<IActionResult> GetYieldReport(CancellationToken cancellationToken)
    {
        var report = await _reportQueries.GetYieldReportAsync(cancellationToken);
        return Ok(report);
    }
}
