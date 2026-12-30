using ClaimTrack.Contracts.Claims.Responses;

namespace ClaimTrack.UnitTests.Claims;

/// <summary>Checks the balance shown in the claim detail. The API tests check that the list agrees.</summary>
public class ClaimBalanceTests
{
    [Theory]
    [InlineData("Submitted", 200)]
    [InlineData("Denied", 200)]
    [InlineData("Appealed", 200)]
    [InlineData("Paid", 0)]
    [InlineData("WrittenOff", 0)]
    public void Balance_IsOwedOnlyOnOpenClaims(string status, int expected)
    {
        var detail = new ClaimResponse { Status = status, BilledAmount = 1000, PaidAmount = 800 };

        Assert.Equal(expected, detail.Balance);
    }
}
