using ClaimTrack.Contracts.Payers.Requests;
using ClaimTrack.Contracts.Payers.Responses;
using ClaimTrack.Services.Common;

namespace ClaimTrack.Services.Payers;

/// <summary>Lists, creates, edits and deletes payers.</summary>
public interface IPayerService
{
    /// <summary>Lists payers in name order.</summary>
    /// <param name="activeOnly">True to leave out inactive payers.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>The payers, or an empty list if there are none.</returns>
    Task<IReadOnlyList<PayerListItem>> GetAllAsync(bool activeOnly, CancellationToken cancellationToken);

    /// <summary>Gets one payer, including the RowVersion needed to edit or delete it.</summary>
    /// <param name="id">The payer's id.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>The payer, or null if it doesn't exist.</returns>
    Task<PayerResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Creates a payer with a unique code and name.</summary>
    /// <param name="request">The new payer's details.</param>
    /// <param name="cancellationToken">Cancels the save if the request is aborted.</param>
    /// <returns>Success with the saved payer, or Duplicate naming the Code or Name field.</returns>
    Task<ServiceResult<PayerResponse>> CreateAsync(CreatePayerRequest request, CancellationToken cancellationToken);

    /// <summary>Updates a payer if nobody else has changed it since it was opened.</summary>
    /// <param name="id">The payer's id.</param>
    /// <param name="request">The new values.</param>
    /// <param name="rowVersion">The version from when the payer was opened.</param>
    /// <param name="cancellationToken">Cancels the save if the request is aborted.</param>
    /// <returns>
    /// Success with the saved payer and its new RowVersion; NotFound; Duplicate naming the Code or Name field;
    /// or ConcurrencyConflict if another user has changed the payer.
    /// </returns>
    Task<ServiceResult<PayerResponse>> UpdateAsync(int id, UpdatePayerRequest request, byte[] rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a payer that has no patients or claims, if nobody else has changed it since it was opened.</summary>
    /// <param name="id">The payer's id.</param>
    /// <param name="rowVersion">The version from when the payer was opened.</param>
    /// <param name="cancellationToken">Cancels the delete if the request is aborted.</param>
    /// <returns>
    /// Success; NotFound; InUse if the payer has patients or claims;
    /// or ConcurrencyConflict if another user has changed the payer.
    /// </returns>
    Task<ServiceResult> DeleteAsync(int id, byte[] rowVersion, CancellationToken cancellationToken);
}
