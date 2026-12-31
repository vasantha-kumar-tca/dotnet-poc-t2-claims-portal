using ClaimTrack.Contracts.Claims;
using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Contracts.Claims.Responses;
using ClaimTrack.Contracts.Common;
using ClaimTrack.Data;
using ClaimTrack.Data.Entities;
using ClaimTrack.Services.Common;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClaimTrack.Services.Claims;

/// <summary>Manages claims in the database with EF Core.</summary>
public class ClaimService : IClaimService
{
    private static readonly FieldError PayerError =
        new(nameof(CreateClaimRequest.PayerId), "The payer does not exist or is inactive.");

    private readonly ClaimTrackContext _dbContext;
    private readonly TimeProvider _clock;

    public ClaimService(ClaimTrackContext dbContext, TimeProvider clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<PagedResult<ClaimListItem>> GetClaimsAsync(ClaimListRequest request, CancellationToken cancellationToken)
    {
        var claims = _dbContext.Claims
            .AsNoTracking()
            .Where(c => request.Status == null || c.Status == request.Status)
            .Where(c => request.PayerId == null || c.PayerId == request.PayerId);

        var totalCount = await claims.CountAsync(cancellationToken);

        var items = await claims
            .OrderByDescending(c => c.SubmittedDate)
            .ThenByDescending(c => c.ClaimId)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new ClaimListItem
            {
                Id = c.ClaimId,
                ClaimNumber = c.ClaimNumber,
                PatientName = c.Patient.FirstName + " " + c.Patient.LastName,
                PayerName = c.Payer.Name,
                ServiceDate = c.ServiceDate,
                SubmittedDate = c.SubmittedDate,
                BilledAmount = c.BilledAmount,
                PaidAmount = c.PaidAmount,
                // Same rule as ClaimBalance, written so that EF Core can turn it into SQL.
                Balance = c.Status == ClaimStatuses.Paid || c.Status == ClaimStatuses.WrittenOff ? 0 : c.BilledAmount - c.PaidAmount,
                Status = c.Status,
                AssignedTo = c.AssignedToUser!.DisplayName,
                RowVersion = c.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ClaimListItem>(items, totalCount);
    }

    /// <inheritdoc />
    public async Task<ClaimResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims
            .AsNoTracking()
            .Include(c => c.Patient)
            .Include(c => c.Payer)
            .Include(c => c.AssignedToUser)
            .Include(c => c.Denials.OrderByDescending(d => d.DeniedDate).ThenByDescending(d => d.DenialId))
                .ThenInclude(d => d.Appeals.OrderByDescending(a => a.AppealDate).ThenByDescending(a => a.AppealId))
            .SingleOrDefaultAsync(c => c.ClaimId == id, cancellationToken);

        return claim is null ? null : ToResponse(claim);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ClaimResponse>> CreateAsync(CreateClaimRequest request, CancellationToken cancellationToken)
    {
        var patient = await _dbContext.Patients.FindAsync([request.PatientId!.Value], cancellationToken);
        var payer = await _dbContext.Payers.FindAsync([request.PayerId!.Value], cancellationToken);
        var assignee = await _dbContext.Users.FindAsync([request.AssignedToUserId!.Value], cancellationToken);

        var errors = CheckReferences(patient, payer, assignee);

        if (errors.Count > 0)
        {
            return Invalid(errors);
        }

        // The database assigns ClaimNumber from its sequence.
        var claim = new Claim
        {
            Patient = patient!,
            Payer = payer!,
            AssignedToUser = assignee,
            ServiceDate = request.ServiceDate!.Value,
            SubmittedDate = request.SubmittedDate ?? _clock.GetToday(),
            BilledAmount = request.BilledAmount!.Value,
            PaidAmount = 0,
            Status = ClaimStatuses.Submitted
        };

        _dbContext.Claims.Add(claim);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsMissingPayer(ex))
        {
            // Another user deleted the payer after the check above.
            return Invalid([PayerError]);
        }

        return new ServiceResult<ClaimResponse>(ResultStatus.Success, ToResponse(claim));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ClaimResponse>> UpdateAsync(int id, UpdateClaimRequest request, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims.FindAsync([id], cancellationToken);

        if (claim is null)
        {
            return NotFound();
        }

        if (claim.Status != ClaimStatuses.Submitted)
        {
            return NotSubmitted();
        }

        var patient = await _dbContext.Patients.FindAsync([request.PatientId!.Value], cancellationToken);
        var payer = await _dbContext.Payers.FindAsync([request.PayerId!.Value], cancellationToken);
        var assignee = await _dbContext.Users.FindAsync([request.AssignedToUserId!.Value], cancellationToken);

        var errors = CheckReferences(patient, payer, assignee);

        if (errors.Count > 0)
        {
            return Invalid(errors);
        }

        claim.Patient = patient!;
        claim.Payer = payer!;
        claim.AssignedToUser = assignee;
        claim.ServiceDate = request.ServiceDate!.Value;
        claim.SubmittedDate = request.SubmittedDate!.Value;
        claim.BilledAmount = request.BilledAmount!.Value;
        claim.UpdatedAt = DateTime.UtcNow;

        _dbContext.Entry(claim).Property(c => c.RowVersion).OriginalValue = rowVersion;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        catch (DbUpdateException ex) when (IsMissingPayer(ex))
        {
            // Another user deleted the payer after the check above.
            return Invalid([PayerError]);
        }

        return new ServiceResult<ClaimResponse>(ResultStatus.Success, ToResponse(claim));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(int id, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims.FindAsync([id], cancellationToken);

        if (claim is null)
        {
            return NotFound();
        }

        if (claim.Status != ClaimStatuses.Submitted)
        {
            return NotSubmitted();
        }

        _dbContext.Entry(claim).Property(c => c.RowVersion).OriginalValue = rowVersion;
        _dbContext.Claims.Remove(claim);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlErrorNumbers.ForeignKeyViolation })
        {
            // The claim has a denial, so it is no longer just Submitted.
            return NotSubmitted();
        }

        return new ServiceResult(ResultStatus.Success);
    }

    // Patients and users can't be deleted, so the payer is the only reference that can disappear before a save.
    private static bool IsMissingPayer(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: SqlErrorNumbers.ForeignKeyViolation } sqlEx
        && sqlEx.Message.Contains("FK_Claims_Payers");

    /// <summary>Checks all three, so the caller gets every error at once.</summary>
    /// <remarks>
    /// A payer or user deactivated between this check and the save still gets the claim. That is accepted: the result is
    /// the same as deactivating them just after the save, and preventing it would mean locking both rows.
    /// </remarks>
    private static List<FieldError> CheckReferences(Patient? patient, Payer? payer, User? assignee)
    {
        var errors = new List<FieldError>();

        if (patient is null)
        {
            errors.Add(new FieldError(nameof(CreateClaimRequest.PatientId), "The patient does not exist."));
        }

        if (payer is not { IsActive: true })
        {
            errors.Add(PayerError);
        }

        if (assignee is not { IsActive: true })
        {
            errors.Add(new FieldError(nameof(CreateClaimRequest.AssignedToUserId), "The assigned user does not exist or is inactive."));
        }

        return errors;
    }

    private static ServiceResult<ClaimResponse> Invalid(IReadOnlyList<FieldError> errors) =>
        new(ResultStatus.Invalid, FieldErrors: errors);

    private static ServiceResult<ClaimResponse> NotFound() =>
        new(ResultStatus.NotFound, Message: "The claim does not exist.");

    private static ServiceResult<ClaimResponse> NotSubmitted() =>
        new(ResultStatus.NotSubmitted, Message: "Only a Submitted claim can be edited or deleted.");

    private static ServiceResult<ClaimResponse> ConcurrencyConflict() =>
        new(ResultStatus.ConcurrencyConflict, Message: "Another user has changed this claim. Please reload it and try again.");

    // Patient, Payer and AssignedToUser must be loaded. Create and edit don't load Denials, because a Submitted claim has none.
    private static ClaimResponse ToResponse(Claim claim) => new()
    {
        Id = claim.ClaimId,
        ClaimNumber = claim.ClaimNumber,
        PatientId = claim.PatientId,
        PatientName = claim.Patient.FirstName + " " + claim.Patient.LastName,
        PatientMrn = claim.Patient.Mrn,
        PatientDateOfBirth = claim.Patient.DateOfBirth,
        PayerId = claim.PayerId,
        PayerName = claim.Payer.Name,
        AssignedToUserId = claim.AssignedToUserId,
        AssignedTo = claim.AssignedToUser?.DisplayName,
        ServiceDate = claim.ServiceDate,
        SubmittedDate = claim.SubmittedDate,
        BilledAmount = claim.BilledAmount,
        PaidAmount = claim.PaidAmount,
        Status = claim.Status,
        RowVersion = claim.RowVersion,
        Denials = claim.Denials.Select(ToDenialResponse).ToList()
    };

    private static DenialResponse ToDenialResponse(Denial denial) => new()
    {
        Id = denial.DenialId,
        ReasonCode = denial.ReasonCode,
        DeniedDate = denial.DeniedDate,
        DeniedAmount = denial.DeniedAmount,
        Note = denial.DenialNote,
        AppealDeadline = denial.AppealDeadline,
        Appeals = denial.Appeals.Select(ToAppealResponse).ToList()
    };

    private static AppealResponse ToAppealResponse(Appeal appeal) => new()
    {
        Id = appeal.AppealId,
        AppealDate = appeal.AppealDate,
        Note = appeal.AppealNote,
        Outcome = appeal.Outcome
    };
}
