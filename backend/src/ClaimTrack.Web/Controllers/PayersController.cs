using ClaimTrack.Contracts.Payers.Requests;
using ClaimTrack.Contracts.Payers.Responses;
using ClaimTrack.Services.Common;
using ClaimTrack.Services.Payers;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.Web.Controllers;

/// <summary>The payers API.</summary>
[ApiController]
[Route("api/payers")]
public class PayersController : ControllerBase
{
    private readonly IPayerService _payers;

    public PayersController(IPayerService payers)
    {
        _payers = payers;
    }

    /// <summary>Lists payers in name order. Set activeOnly to true to leave out inactive payers.</summary>
    /// <response code="200">The payers.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PayerListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken, [FromQuery] bool activeOnly = false)
    {
        return Ok(await _payers.GetAllAsync(activeOnly, cancellationToken));
    }

    /// <summary>Gets one payer, with the ETag needed to edit or delete it.</summary>
    /// <response code="200">The payer.</response>
    /// <response code="404">The payer does not exist.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<PayerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var payer = await _payers.GetByIdAsync(id, cancellationToken);

        if (payer is null)
        {
            return NotFound();
        }

        this.SetETag(payer.RowVersion);
        return Ok(payer);
    }

    /// <summary>Creates a payer.</summary>
    /// <response code="201">The new payer.</response>
    /// <response code="400">A field is missing or not valid.</response>
    /// <response code="409">Another payer has the same code or name.</response>
    [HttpPost]
    [ProducesResponseType<PayerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreatePayerRequest request, CancellationToken cancellationToken)
    {
        var result = await _payers.CreateAsync(request, cancellationToken);

        if (result.Status != ResultStatus.Success)
        {
            return Failure(result);
        }

        this.SetETag(result.Value!.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>Edits a payer. Send its ETag in the If-Match header.</summary>
    /// <response code="200">The saved payer, with its new ETag.</response>
    /// <response code="400">A field is missing or not valid, or If-Match is not a valid ETag.</response>
    /// <response code="404">The payer does not exist.</response>
    /// <response code="409">Another payer has the same code or name.</response>
    /// <response code="412">Another user has changed the payer since it was opened.</response>
    /// <response code="428">The If-Match header is missing.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<PayerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(
        int id, UpdatePayerRequest request, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken cancellationToken)
    {
        if (this.ReadIfMatch(ifMatch, out var rowVersion) is { } error)
        {
            return error;
        }

        var result = await _payers.UpdateAsync(id, request, rowVersion, cancellationToken);

        if (result.Status != ResultStatus.Success)
        {
            return Failure(result);
        }

        this.SetETag(result.Value!.RowVersion);
        return Ok(result.Value);
    }

    /// <summary>Deletes a payer that has no patients or claims. Send its ETag in the If-Match header.</summary>
    /// <response code="204">The payer was deleted.</response>
    /// <response code="400">The If-Match header is not a valid ETag.</response>
    /// <response code="404">The payer does not exist.</response>
    /// <response code="409">The payer has patients or claims.</response>
    /// <response code="412">Another user has changed the payer since it was opened.</response>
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

        var result = await _payers.DeleteAsync(id, rowVersion, cancellationToken);
        return result.Status == ResultStatus.Success ? NoContent() : Failure(result);
    }

    /// <summary>Turns a refused operation into a 404, 412 or 409 response.</summary>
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

        if (result.FieldErrors is { } fieldErrors)
        {
            foreach (var error in fieldErrors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }

            return ValidationProblem(statusCode: StatusCodes.Status409Conflict, modelStateDictionary: ModelState);
        }

        return Problem(detail: result.Message, statusCode: StatusCodes.Status409Conflict);
    }
}
