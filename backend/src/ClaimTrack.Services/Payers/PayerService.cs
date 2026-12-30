using ClaimTrack.Contracts.Payers.Requests;
using ClaimTrack.Contracts.Payers.Responses;
using ClaimTrack.Data;
using ClaimTrack.Data.Entities;
using ClaimTrack.Services.Common;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClaimTrack.Services.Payers;

/// <summary>Manages payers in the database with EF Core.</summary>
public class PayerService : IPayerService
{
    private readonly ClaimTrackContext _dbContext;

    public PayerService(ClaimTrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayerListItem>> GetAllAsync(bool activeOnly, CancellationToken cancellationToken)
    {
        return await _dbContext.Payers
            .AsNoTracking()
            .Where(p => !activeOnly || p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new PayerListItem
            {
                Id = p.PayerId,
                Code = p.PayerCode,
                Type = p.PayerType,
                Name = p.Name,
                Phone = p.Phone,
                AppealWindowDays = p.AppealWindowDays,
                IsActive = p.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PayerResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Payers
            .AsNoTracking()
            .Where(p => p.PayerId == id)
            .Select(p => new PayerResponse
            {
                Id = p.PayerId,
                Code = p.PayerCode,
                Type = p.PayerType,
                Name = p.Name,
                Phone = p.Phone,
                AppealWindowDays = p.AppealWindowDays,
                IsActive = p.IsActive,
                RowVersion = p.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PayerResponse>> CreateAsync(CreatePayerRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var name = request.Name.Trim();

        if (await _dbContext.Payers.AnyAsync(p => p.PayerCode == code, cancellationToken))
        {
            return DuplicateCode();
        }

        if (await _dbContext.Payers.AnyAsync(p => p.Name == name, cancellationToken))
        {
            return DuplicateName();
        }

        var payer = new Payer
        {
            PayerCode = code,
            PayerType = request.Type,
            Name = name,
            Phone = CleanPhone(request.Phone),
            AppealWindowDays = request.AppealWindowDays,
            IsActive = request.IsActive
        };

        _dbContext.Payers.Add(payer);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlErrorNumbers.DuplicateInUniqueIndex or SqlErrorNumbers.DuplicateInUniqueConstraint } sqlEx)
        {
            // Another user saved the same code or name after the checks above.
            return sqlEx.Message.Contains("UX_Payers_PayerCode") ? DuplicateCode() : DuplicateName();
        }

        return new ServiceResult<PayerResponse>(ResultStatus.Success, ToResponse(payer));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<PayerResponse>> UpdateAsync(int id, UpdatePayerRequest request, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var payer = await _dbContext.Payers.FindAsync([id], cancellationToken);

        if (payer is null)
        {
            return NotFound();
        }

        var code = request.Code.Trim();
        var name = request.Name.Trim();

        if (await _dbContext.Payers.AnyAsync(p => p.PayerCode == code && p.PayerId != id, cancellationToken))
        {
            return DuplicateCode();
        }

        if (await _dbContext.Payers.AnyAsync(p => p.Name == name && p.PayerId != id, cancellationToken))
        {
            return DuplicateName();
        }

        payer.PayerCode = code;
        payer.PayerType = request.Type;
        payer.Name = name;
        payer.Phone = CleanPhone(request.Phone);
        payer.IsActive = request.IsActive!.Value;
        payer.AppealWindowDays = request.AppealWindowDays!.Value;
        payer.UpdatedAt = DateTime.UtcNow;

        _dbContext.Entry(payer).Property(p => p.RowVersion).OriginalValue = rowVersion;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlErrorNumbers.DuplicateInUniqueIndex or SqlErrorNumbers.DuplicateInUniqueConstraint } sqlEx)
        {
            // Another user saved the same code or name after the checks above.
            return sqlEx.Message.Contains("UX_Payers_PayerCode") ? DuplicateCode() : DuplicateName();
        }

        return new ServiceResult<PayerResponse>(ResultStatus.Success, ToResponse(payer));
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(int id, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var payer = await _dbContext.Payers.FindAsync([id], cancellationToken);

        if (payer is null)
        {
            return NotFound();
        }

        var inUse = await _dbContext.Patients.AnyAsync(p => p.PayerId == id, cancellationToken)
            || await _dbContext.Claims.AnyAsync(c => c.PayerId == id, cancellationToken);

        if (inUse)
        {
            return InUse();
        }

        _dbContext.Entry(payer).Property(p => p.RowVersion).OriginalValue = rowVersion;
        _dbContext.Payers.Remove(payer);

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
            // A patient or claim was added for this payer after the check above.
            return InUse();
        }

        return new ServiceResult(ResultStatus.Success);
    }

    /// <summary>Trims the phone number. A blank one is saved as null, which means it isn't known.</summary>
    private static string? CleanPhone(string? phone) => string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    private static ServiceResult<PayerResponse> DuplicateCode() =>
        new(ResultStatus.Duplicate, FieldErrors: [new(nameof(CreatePayerRequest.Code), "A payer with this code already exists.")]);

    private static ServiceResult<PayerResponse> DuplicateName() =>
        new(ResultStatus.Duplicate, FieldErrors: [new(nameof(CreatePayerRequest.Name), "A payer with this name already exists.")]);

    private static ServiceResult<PayerResponse> NotFound() =>
        new(ResultStatus.NotFound, Message: "The payer does not exist.");

    private static ServiceResult<PayerResponse> ConcurrencyConflict() =>
        new(ResultStatus.ConcurrencyConflict, Message: "Another user has changed this payer. Please reload it and try again.");

    private static ServiceResult InUse() =>
        new(ResultStatus.InUse, Message: "This payer has patients or claims. Deactivate it instead.");

    private static PayerResponse ToResponse(Payer payer) => new()
    {
        Id = payer.PayerId,
        Code = payer.PayerCode,
        Name = payer.Name,
        Type = payer.PayerType,
        Phone = payer.Phone,
        AppealWindowDays = payer.AppealWindowDays,
        IsActive = payer.IsActive,
        RowVersion = payer.RowVersion
    };
}
