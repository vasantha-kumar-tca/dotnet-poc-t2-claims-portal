using System.ComponentModel.DataAnnotations;

using ClaimTrack.Contracts.Common;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>Date and amount rules shared by claim create and edit.</summary>
/// <remarks>
/// Each rule is attached to its field, not to the whole request, because ASP.NET Core skips whole-request checks
/// when a field has already failed. The caller would then see only some of the errors.
/// Missing values are left to the Required attribute.
/// </remarks>
public static class ClaimRequestRules
{
    /// <summary>The largest value the decimal(12,2) column can hold.</summary>
    private const decimal MaxBilledAmount = 9_999_999_999.99m;

    /// <summary>Checks that the service date isn't in the future.</summary>
    /// <param name="serviceDate">The day the patient received care.</param>
    /// <param name="context">Supplies the clock that decides what today is.</param>
    /// <returns>The error, or Success if the date is valid.</returns>
    public static ValidationResult? CheckServiceDate(DateOnly? serviceDate, ValidationContext context) =>
        serviceDate > GetToday(context) ? Error("Service date can't be in the future.", context) : ValidationResult.Success;

    /// <summary>Checks that the submitted date isn't in the future or before the service date.</summary>
    /// <param name="submittedDate">The day the claim was sent to the payer.</param>
    /// <param name="context">Supplies the clock, and the request that holds the service date.</param>
    /// <returns>The error, or Success if the date is valid.</returns>
    public static ValidationResult? CheckSubmittedDate(DateOnly? submittedDate, ValidationContext context)
    {
        if (submittedDate > GetToday(context))
        {
            return Error("Submitted date can't be in the future.", context);
        }

        var serviceDate = context.ObjectInstance switch
        {
            CreateClaimRequest create => create.ServiceDate,
            UpdateClaimRequest update => update.ServiceDate,
            _ => throw new InvalidOperationException("This rule only applies to claim requests.")
        };

        return submittedDate < serviceDate
            ? Error("Submitted date can't be before the service date.", context)
            : ValidationResult.Success;
    }

    /// <summary>Checks that the billed amount is in range and has at most 2 decimal places.</summary>
    /// <param name="billedAmount">The amount charged to the payer.</param>
    /// <param name="context">Names the field being checked.</param>
    /// <returns>The error, or Success if the amount is valid.</returns>
    public static ValidationResult? CheckBilledAmount(decimal? billedAmount, ValidationContext context)
    {
        if (billedAmount is <= 0 or > MaxBilledAmount)
        {
            return Error("Billed amount must be greater than 0 and no more than 9,999,999,999.99.", context);
        }

        // The column would drop the extra decimals without an error.
        return billedAmount is { } amount && decimal.Round(amount, 2) != amount
            ? Error("Billed amount can't have more than 2 decimal places.", context)
            : ValidationResult.Success;
    }

    private static DateOnly GetToday(ValidationContext context)
    {
        // Fail if the clock is missing. The server's own date can be a day off for the billing team.
        var clock = (TimeProvider?)context.GetService(typeof(TimeProvider))
            ?? throw new InvalidOperationException("A TimeProvider must be registered to validate claim dates.");
        return clock.GetToday();
    }

    private static ValidationResult Error(string message, ValidationContext context) => new(message, [context.MemberName!]);
}
