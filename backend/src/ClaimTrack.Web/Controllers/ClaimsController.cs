using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Contracts.Claims.Responses;
using ClaimTrack.Contracts.Common;
using ClaimTrack.Services.Claims;
using ClaimTrack.Services.Common;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.Web.Controllers;

/// <summary>The claims API.</summary>
[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claims;

    public ClaimsController(IClaimService claims)
    {
        _claims = claims;
    }

    /// <summary>Lists claims a page at a time, newest submitted date first.</summary>
    /// <response code="200">The claims on the page and the number of matching claims.</response>
    /// <response code="400">A paging or filter value is not valid.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<ClaimListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetClaims([FromQuery] ClaimListRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _claims.GetClaimsAsync(request, cancellationToken));
    }

    /// <summary>Gets one claim with its denials and appeals, including the rowVersion needed to edit it.</summary>
    /// <response code="200">The claim.</response>
    /// <response code="404">The claim does not exist.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var claim = await _claims.GetByIdAsync(id, cancellationToken);
        return claim is null ? NotFound() : Ok(claim);
    }

    /// <summary>Creates a claim.</summary>
    /// <response code="201">The new claim, with its claim number.</response>
    /// <response code="400">A field is missing or not valid.</response>
    [HttpPost]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateClaimRequest request, CancellationToken cancellationToken)
    {
        var result = await _claims.CreateAsync(request, cancellationToken);
        return result.Status == ResultStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : Failure(result);
    }

    /// <summary>Edits a Submitted claim.</summary>
    /// <response code="200">The saved claim, with its new rowVersion.</response>
    /// <response code="400">A field is missing or not valid.</response>
    /// <response code="404">The claim does not exist.</response>
    /// <response code="409">The claim is no longer Submitted, or another user has changed it.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateClaimRequest request, CancellationToken cancellationToken)
    {
        var result = await _claims.UpdateAsync(id, request, cancellationToken);
        return result.Status == ResultStatus.Success ? Ok(result.Value) : Failure(result);
    }

    /// <summary>Deletes a Submitted claim.</summary>
    /// <response code="204">The claim was deleted.</response>
    /// <response code="404">The claim does not exist.</response>
    /// <response code="409">The claim is no longer Submitted, or another user changed it during the delete.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _claims.DeleteAsync(id, cancellationToken);
        return result.Status == ResultStatus.Success ? NoContent() : Failure(result);
    }

    /// <summary>Turns a refused operation into a 404, 409 or 400 response.</summary>
    private ActionResult Failure(ServiceResult result)
    {
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ResultStatus.Invalid)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "The value is not valid.");
            return ValidationProblem(ModelState);
        }

        return Problem(detail: result.Message, statusCode: StatusCodes.Status409Conflict);
    }
}
