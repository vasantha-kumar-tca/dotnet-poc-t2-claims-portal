using System.ComponentModel.DataAnnotations;

using ClaimTrack.Contracts.Reports.Requests;

namespace ClaimTrack.UnitTests.Reports;

/// <summary>Checks the validation rules on the report requests.</summary>
public class ReportRequestTests
{
    private static readonly DateOnly Day = new(2026, 6, 15);

    [Fact]
    public void RequiredDatesLeftOut_AreInvalid()
    {
        Assert.Equal(["FromDate", "ToDate"], InvalidFields(new DenialRateRequest()));
        Assert.Equal(["AsOfDate"], InvalidFields(new ArAgingRequest()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void DenialRate_ToDateOnOrAfterFromDate_IsValid(int days)
    {
        Assert.Empty(InvalidFields(new DenialRateRequest { FromDate = Day, ToDate = Day.AddDays(days) }));
    }

    [Fact]
    public void DenialRate_ToDateBeforeFromDate_IsInvalid()
    {
        Assert.Equal(["ToDate"], InvalidFields(new DenialRateRequest { FromDate = Day, ToDate = Day.AddDays(-1) }));
    }

    [Fact]
    public void ArAging_DateGiven_IsValid()
    {
        Assert.Empty(InvalidFields(new ArAgingRequest { AsOfDate = Day }));
    }

    private static string[] InvalidFields(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).Distinct().Order().ToArray();
    }
}
