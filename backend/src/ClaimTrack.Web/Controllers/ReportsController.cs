using ClaimTrack.Contracts.Reports.Requests;
using ClaimTrack.Contracts.Reports.Responses;
using ClaimTrack.Services.Reports;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.Web.Controllers;

/// <summary>The reports API.</summary>
[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Gets the denial rate per payer for claims submitted in a date range, highest rate first.</summary>
    /// <response code="200">One item per payer with claims in the range.</response>
    /// <response code="400">A date is missing or not valid, or the range is reversed.</response>
    [HttpGet("denial-rate")]
    [ProducesResponseType<IReadOnlyList<DenialRateItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDenialRate([FromQuery] DenialRateRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _reports.GetDenialRateByPayerAsync(request, cancellationToken));
    }

    /// <summary>Gets the open balance per payer, split by claim age, largest balance first.</summary>
    /// <response code="200">One item per payer with an open balance.</response>
    /// <response code="400">The as-of date is missing or not valid.</response>
    [HttpGet("ar-aging")]
    [ProducesResponseType<IReadOnlyList<ArAgingItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetArAging([FromQuery] ArAgingRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _reports.GetArAgingAsync(request, cancellationToken));
    }
}
