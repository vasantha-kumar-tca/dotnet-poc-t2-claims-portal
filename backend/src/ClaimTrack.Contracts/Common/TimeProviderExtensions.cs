namespace ClaimTrack.Contracts.Common;

/// <summary>Reads the current date from a clock.</summary>
public static class TimeProviderExtensions
{
    /// <summary>Gets today's date in the clock's own time zone.</summary>
    /// <param name="clock">The clock to read.</param>
    /// <returns>Today's date.</returns>
    public static DateOnly GetToday(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
