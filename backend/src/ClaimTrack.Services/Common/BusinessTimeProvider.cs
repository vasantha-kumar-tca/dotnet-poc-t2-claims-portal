namespace ClaimTrack.Services.Common;

/// <summary>The system clock in the billing team's time zone, so "today" doesn't depend on where the server runs.</summary>
public class BusinessTimeProvider : TimeProvider
{
    /// <summary>Creates a clock for a time zone.</summary>
    /// <param name="timeZone">The billing team's time zone.</param>
    public BusinessTimeProvider(TimeZoneInfo timeZone)
    {
        LocalTimeZone = timeZone;
    }

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone { get; }
}
