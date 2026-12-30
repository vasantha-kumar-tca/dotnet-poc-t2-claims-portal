using System.ComponentModel.DataAnnotations;

using ClaimTrack.Contracts.Claims;
using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Services.Common;

namespace ClaimTrack.UnitTests.Claims;

/// <summary>Checks the validation rules on the claim requests.</summary>
public class ClaimRequestTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    // 1:00 AM on 15 June in India, which is still 14 June in UTC.
    private static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 6, 14, 19, 30, 0, TimeSpan.Zero));

    private static readonly CreateClaimRequest ValidCreate = new()
    {
        PatientId = 1,
        PayerId = 1,
        AssignedToUserId = 1,
        ServiceDate = Today.AddDays(-5),
        SubmittedDate = Today.AddDays(-2),
        BilledAmount = 250.00m,
    };

    private static readonly UpdateClaimRequest ValidUpdate = new()
    {
        PatientId = 1,
        PayerId = 1,
        AssignedToUserId = 1,
        ServiceDate = Today.AddDays(-5),
        SubmittedDate = Today.AddDays(-2),
        BilledAmount = 250.00m,
    };

    [Fact]
    public void ValidRequests_HaveNoErrors()
    {
        Assert.Empty(InvalidFields(ValidCreate));
        Assert.Empty(InvalidFields(ValidUpdate));
    }

    [Fact]
    public void Create_SubmittedDateLeftOut_IsValid()
    {
        Assert.Empty(InvalidFields(ValidCreate with { SubmittedDate = null }));
    }

    [Fact]
    public void Create_ServiceAndSubmittedTodayInIndia_IsValid()
    {
        Assert.Empty(InvalidFields(ValidCreate with { ServiceDate = Today, SubmittedDate = Today }));
    }

    [Fact]
    public void Create_RequiredValuesLeftOut_AreInvalid()
    {
        Assert.Equal(
            ["AssignedToUserId", "BilledAmount", "PatientId", "PayerId", "ServiceDate"],
            InvalidFields(new CreateClaimRequest()));
    }

    [Fact]
    public void Update_RequiredValuesLeftOut_AreInvalid()
    {
        Assert.Equal(
            ["AssignedToUserId", "BilledAmount", "PatientId", "PayerId", "ServiceDate", "SubmittedDate"],
            InvalidFields(new UpdateClaimRequest()));
    }

    [Fact]
    public void SubmittedBeforeServiceDate_IsInvalid()
    {
        var submitted = Today.AddDays(-6);

        Assert.Equal(["SubmittedDate"], InvalidFields(ValidCreate with { SubmittedDate = submitted }));
        Assert.Equal(["SubmittedDate"], InvalidFields(ValidUpdate with { SubmittedDate = submitted }));
    }

    [Fact]
    public void Create_DatesInFuture_AreInvalid()
    {
        var tomorrow = Today.AddDays(1);

        Assert.Equal(["SubmittedDate"], InvalidFields(ValidCreate with { SubmittedDate = tomorrow }));
        Assert.Equal(
            ["ServiceDate", "SubmittedDate"],
            InvalidFields(ValidCreate with { ServiceDate = tomorrow, SubmittedDate = tomorrow }));
    }

    [Fact]
    public void Create_MissingAndWrongValues_AreAllReported()
    {
        var request = new CreateClaimRequest { ServiceDate = Today, SubmittedDate = Today.AddDays(-1), BilledAmount = -5 };

        Assert.Equal(["AssignedToUserId", "BilledAmount", "PatientId", "PayerId", "SubmittedDate"], InvalidFields(request));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("9999999999.99")]
    [InlineData("10.500")]
    public void Create_BilledAmountWithinLimits_IsValid(string amount)
    {
        Assert.Empty(InvalidFields(ValidCreate with { BilledAmount = Amount(amount) }));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.005")]
    [InlineData("10000000000")]
    public void Create_BilledAmountOutsideLimits_IsInvalid(string amount)
    {
        Assert.Equal(["BilledAmount"], InvalidFields(ValidCreate with { BilledAmount = Amount(amount) }));
    }

    [Fact]
    public void List_NothingGiven_UsesDefaults()
    {
        var request = new ClaimListRequest();

        Assert.Empty(InvalidFields(request));
        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
    }

    [Fact]
    public void List_EveryStatus_IsValid()
    {
        Assert.All(ClaimStatuses.All, status => Assert.Empty(InvalidFields(new ClaimListRequest { Status = status })));
    }

    [Theory]
    [InlineData(0, 20, null, "Page")]
    [InlineData(1, 0, null, "PageSize")]
    [InlineData(1, 101, null, "PageSize")]
    [InlineData(1, 20, "Open", "Status")]
    public void List_ValueNotAllowed_IsInvalid(int page, int pageSize, string? status, string field)
    {
        var request = new ClaimListRequest { Page = page, PageSize = pageSize, Status = status };

        Assert.Equal([field], InvalidFields(request));
    }

    private static decimal Amount(string value) =>
        decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private static string[] InvalidFields(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request, new ClockServices(), items: null), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).Distinct().Order().ToArray();
    }

    /// <summary>Gives the validation rules the fixed clock, as the app's services do at run time.</summary>
    private sealed class ClockServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(TimeProvider) ? Clock : null;
    }

    /// <summary>The India business clock, stopped at one moment.</summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : BusinessTimeProvider(TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"))
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
