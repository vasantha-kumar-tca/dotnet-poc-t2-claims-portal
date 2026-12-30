namespace ClaimTrack.Contracts.Claims;

/// <summary>Works out what is still owed on a claim.</summary>
/// <remarks>The claims list repeats this rule in its query, so that SQL Server can sort and total by balance. Change both together.</remarks>
internal static class ClaimBalance
{
    /// <summary>Gets billed minus paid for an open claim. A closed claim is settled, so nothing is owed on it.</summary>
    /// <param name="status">The claim's status.</param>
    /// <param name="billedAmount">The amount charged to the payer.</param>
    /// <param name="paidAmount">The amount received so far.</param>
    /// <returns>The balance, or 0 for a claim that is Paid or WrittenOff.</returns>
    public static decimal Calculate(string status, decimal billedAmount, decimal paidAmount) =>
        status is ClaimStatuses.Paid or ClaimStatuses.WrittenOff ? 0 : billedAmount - paidAmount;
}
