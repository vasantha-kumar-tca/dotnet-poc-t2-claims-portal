using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Contracts.Claims.Responses;
using ClaimTrack.Contracts.Common;
using ClaimTrack.Services.Common;

namespace ClaimTrack.Services.Claims;

/// <summary>Lists, creates, edits and deletes claims.</summary>
public interface IClaimService
{
    /// <summary>Gets one page of claims, newest submitted date first.</summary>
    /// <param name="request">The page to get, and optional status and payer filters.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>The claims on that page and the number of matching claims on all pages.</returns>
    Task<PagedResult<ClaimListItem>> GetClaimsAsync(ClaimListRequest request, CancellationToken cancellationToken);

    /// <summary>Gets one claim with its denials and appeals, and the RowVersion needed to edit or delete it.</summary>
    /// <param name="id">The claim's id.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>The claim, or null if it doesn't exist.</returns>
    Task<ClaimResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Creates a Submitted claim with the next claim number and a paid amount of 0.</summary>
    /// <param name="request">The new claim's details.</param>
    /// <param name="cancellationToken">Cancels the save if the request is aborted.</param>
    /// <returns>Success with the saved claim, or Invalid with an error for each of PatientId, PayerId and AssignedToUserId at fault.</returns>
    Task<ServiceResult<ClaimResponse>> CreateAsync(CreateClaimRequest request, CancellationToken cancellationToken);

    /// <summary>Updates a Submitted claim if nobody else has changed it since it was opened.</summary>
    /// <param name="id">The claim's id.</param>
    /// <param name="request">The new values.</param>
    /// <param name="rowVersion">The version from when the claim was opened.</param>
    /// <param name="cancellationToken">Cancels the save if the request is aborted.</param>
    /// <returns>
    /// Success with the saved claim and its new RowVersion; NotFound; NotSubmitted if the claim has moved on;
    /// Invalid with an error for each of PatientId, PayerId and AssignedToUserId at fault;
    /// or ConcurrencyConflict if another user has changed the claim.
    /// </returns>
    Task<ServiceResult<ClaimResponse>> UpdateAsync(int id, UpdateClaimRequest request, byte[] rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a Submitted claim if nobody else has changed it since it was opened.</summary>
    /// <param name="id">The claim's id.</param>
    /// <param name="rowVersion">The version from when the claim was opened.</param>
    /// <param name="cancellationToken">Cancels the delete if the request is aborted.</param>
    /// <returns>
    /// Success; NotFound; NotSubmitted if the claim has moved on;
    /// or ConcurrencyConflict if another user has changed the claim.
    /// </returns>
    Task<ServiceResult> DeleteAsync(int id, byte[] rowVersion, CancellationToken cancellationToken);
}
