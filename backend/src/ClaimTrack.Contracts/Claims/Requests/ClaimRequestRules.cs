using System.ComponentModel.DataAnnotations;

using ClaimTrack.Contracts.Common;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>Date and amount rules shared by claim create and edit.</summary>
internal static class ClaimRequestRules
{
    /// <summary>The largest value the decimal(12,2) column can hold.</summary>
    private const decimal MaxBilledAmount = 9_999_999_999.99m;

    /// <summary>Checks the dates and the billed amount. Missing values are left to the Required attribute.</summary>
    /// <param name="serviceDate">The day the patient received care.</param>
    /// <param name="submittedDate">The day the claim was sent to the payer.</param>
    /// <param name="billedAmount">The amount charged to the payer.</param>
    /// <param name="validationContext">Supplies the clock that decides what today is.</param>
    /// <returns>One error for each broken rule, or none if the values are valid.</returns>
    public static IEnumerable<ValidationResult> Validate(
        DateOnly? serviceDate, DateOnly? submittedDate, decimal? billedAmount, ValidationContext validationContext)
    {
        // Fail if the clock is missing. The server's own date can be a day off for the billing team.
        var clock = (TimeProvider?)validationContext.GetService(typeof(TimeProvider))
            ?? throw new InvalidOperationException("A TimeProvider must be registered to validate claim dates.");
        var today = clock.GetToday();

        if (serviceDate > today)
        {
            yield return new ValidationResult(
                "Service date can't be in the future.", [nameof(CreateClaimRequest.ServiceDate)]);
        }

        if (submittedDate > today)
        {
            yield return new ValidationResult(
                "Submitted date can't be in the future.", [nameof(CreateClaimRequest.SubmittedDate)]);
        }

        if (submittedDate < serviceDate)
        {
            yield return new ValidationResult(
                "Submitted date can't be before the service date.", [nameof(CreateClaimRequest.SubmittedDate)]);
        }

        if (billedAmount is <= 0 or > MaxBilledAmount)
        {
            yield return new ValidationResult(
                "Billed amount must be greater than 0 and no more than 9,999,999,999.99.", [nameof(CreateClaimRequest.BilledAmount)]);
        }
        else if (billedAmount is { } amount && decimal.Round(amount, 2) != amount)
        {
            // The column would drop the extra decimals without an error.
            yield return new ValidationResult(
                "Billed amount can't have more than 2 decimal places.", [nameof(CreateClaimRequest.BilledAmount)]);
        }
    }
}
