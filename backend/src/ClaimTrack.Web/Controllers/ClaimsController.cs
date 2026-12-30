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

    /// <summary>Gets one claim with its denials and appeals, with the ETag needed to edit or delete it.</summary>
    /// <response code="200">The claim.</response>
    /// <response code="404">The claim does not exist.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var claim = await _claims.GetByIdAsync(id, cancellationToken);

        if (claim is null)
        {
            return NotFound();
        }

        this.SetETag(claim.RowVersion);
        return Ok(claim);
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

        if (result.Status != ResultStatus.Success)
        {
            return Failure(result);
        }

        this.SetETag(result.Value!.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>Edits a Submitted claim. Send its ETag in the If-Match header.</summary>
    /// <response code="200">The saved claim, with its new ETag.</response>
    /// <response code="400">A field is missing or not valid, or If-Match is not a valid ETag.</response>
    /// <response code="404">The claim does not exist.</response>
    /// <response code="409">The claim is no longer Submitted.</response>
    /// <response code="412">Another user has changed the claim since it was opened.</response>
    /// <response code="428">The If-Match header is missing.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ClaimResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(
        int id, UpdateClaimRequest request, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken cancellationToken)
    {
        if (this.ReadIfMatch(ifMatch, out var rowVersion) is { } error)
        {
            return error;
        }

        var result = await _claims.UpdateAsync(id, request, rowVersion, cancellationToken);

        if (result.Status != ResultStatus.Success)
        {
            return Failure(result);
        }

        this.SetETag(result.Value!.RowVersion);
        return Ok(result.Value);
    }

    /// <summary>Deletes a Submitted claim. Send its ETag in the If-Match header.</summary>
    /// <response code="204">The claim was deleted.</response>
    /// <response code="400">The If-Match header is not a valid ETag.</response>
    /// <response code="404">The claim does not exist.</response>
    /// <response code="409">The claim is no longer Submitted.</response>
    /// <response code="412">Another user has changed the claim since it was opened.</response>
    /// <response code="428">The If-Match header is missing.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Delete(int id, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken cancellationToken)
    {
        if (this.ReadIfMatch(ifMatch, out var rowVersion) is { } error)
        {
            return error;
        }

        var result = await _claims.DeleteAsync(id, rowVersion, cancellationToken);
        return result.Status == ResultStatus.Success ? NoContent() : Failure(result);
    }

    /// <summary>Turns a refused operation into a 404, 412, 409 or 400 response.</summary>
    private ActionResult Failure(ServiceResult result)
    {
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ResultStatus.ConcurrencyConflict)
        {
            return Problem(detail: result.Message, statusCode: StatusCodes.Status412PreconditionFailed);
        }

        if (result.Status == ResultStatus.Invalid)
        {
            foreach (var error in result.FieldErrors ?? [])
            {
                ModelState.AddModelError(error.Field, error.Message);
            }

            return ValidationProblem(ModelState);
        }

        return Problem(detail: result.Message, statusCode: StatusCodes.Status409Conflict);
    }
}
