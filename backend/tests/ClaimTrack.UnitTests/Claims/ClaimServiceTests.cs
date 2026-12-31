using ClaimTrack.Contracts.Claims;
using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Data.Entities;
using ClaimTrack.Services.Claims;
using ClaimTrack.Services.Common;
using ClaimTrack.UnitTests.Common;

using Microsoft.EntityFrameworkCore;

using Moq;

namespace ClaimTrack.UnitTests.Claims;

/// <summary>Checks the claim rules that need the database, using a mocked one.</summary>
public class ClaimServiceTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);
    private static readonly byte[] SavedVersion = [0, 0, 0, 0, 0, 0, 0, 2];

    // An older version than the saved one, so a test can tell which of the two was used.
    private static readonly byte[] ClientVersion = [0, 0, 0, 0, 0, 0, 0, 1];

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
        PatientId = 2,
        PayerId = 2,
        AssignedToUserId = 2,
        ServiceDate = Today.AddDays(-4),
        SubmittedDate = Today.AddDays(-1),
        BilledAmount = 300.00m,
    };

    private readonly MockDatabase _database = new();
    private readonly ClaimService _service;

    public ClaimServiceTests()
    {
        _database.Patients.Rows.Add(new Patient { PatientId = 1, FirstName = "Amelia", LastName = "Costa", Mrn = "MRN-1" });
        _database.Patients.Rows.Add(new Patient { PatientId = 2, FirstName = "Noah", LastName = "Reed", Mrn = "MRN-2" });
        _database.Payers.Rows.Add(NewPayer(1, "Summit Health Plan", isActive: true));
        _database.Payers.Rows.Add(NewPayer(2, "Northstar Mutual", isActive: true));
        _database.Payers.Rows.Add(NewPayer(3, "Closed Insurance", isActive: false));
        _database.Users.Rows.Add(new User { UserId = 1, DisplayName = "Asha Biller", IsActive = true });
        _database.Users.Rows.Add(new User { UserId = 2, DisplayName = "Ben Biller", IsActive = true });
        _database.Users.Rows.Add(new User { UserId = 3, DisplayName = "Former Biller", IsActive = false });

        // 1:00 AM on 15 June in India, which is still 14 June in UTC.
        var clock = new Mock<TimeProvider> { CallBase = true };
        clock.Setup(c => c.GetUtcNow()).Returns(new DateTimeOffset(2026, 6, 14, 19, 30, 0, TimeSpan.Zero));
        clock.Setup(c => c.LocalTimeZone).Returns(TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"));

        _service = new ClaimService(_database.Context, clock.Object);
    }

    [Fact]
    public async Task GetClaims_ReturnsOnePageNewestFirstWithTheTotal()
    {
        AddClaim(1, submitted: Today.AddDays(-3));
        AddClaim(2, submitted: Today.AddDays(-1));
        AddClaim(3, submitted: Today.AddDays(-2));
        AddClaim(4, submitted: Today.AddDays(-2));

        var first = await _service.GetClaimsAsync(new ClaimListRequest { Page = 1, PageSize = 3 }, CancellationToken.None);
        var second = await _service.GetClaimsAsync(new ClaimListRequest { Page = 2, PageSize = 3 }, CancellationToken.None);

        // Claims 3 and 4 have the same date, so the higher id comes first.
        Assert.Equal([2, 4, 3], first.Items.Select(c => c.Id));
        Assert.Equal([1], second.Items.Select(c => c.Id));
        Assert.Equal(4, first.TotalCount);
        Assert.Equal(4, second.TotalCount);
    }

    [Fact]
    public async Task GetClaims_FiltersByStatusAndPayer()
    {
        AddClaim(1, payerId: 1);
        AddClaim(2, payerId: 2);
        AddClaim(3, payerId: 2, status: ClaimStatuses.Paid);

        var result = await _service.GetClaimsAsync(
            new ClaimListRequest { Status = ClaimStatuses.Submitted, PayerId = 2 }, CancellationToken.None);

        Assert.Equal([2], result.Items.Select(c => c.Id));
        Assert.Equal(1, result.TotalCount);
    }

    [Theory]
    [InlineData(ClaimStatuses.Submitted, 150)]
    [InlineData(ClaimStatuses.Denied, 150)]
    [InlineData(ClaimStatuses.Appealed, 150)]
    [InlineData(ClaimStatuses.Paid, 0)]
    [InlineData(ClaimStatuses.WrittenOff, 0)]
    public async Task GetClaims_BalanceMatchesTheClaimDetail(string status, int expected)
    {
        AddClaim(1, status: status).PaidAmount = 100;

        var list = await _service.GetClaimsAsync(new ClaimListRequest(), CancellationToken.None);
        var detail = await _service.GetByIdAsync(1, CancellationToken.None);

        Assert.Equal(expected, list.Items[0].Balance);
        Assert.Equal(expected, detail!.Balance);
    }

    [Fact]
    public async Task GetById_ReturnsTheClaimWithItsDenialsAndAppeals()
    {
        var claim = AddClaim(1, status: ClaimStatuses.Appealed);
        claim.Denials.Add(new Denial
        {
            DenialId = 7,
            ReasonCode = "CO-16",
            Appeals = [new Appeal { AppealId = 9, Outcome = "Pending" }],
        });

        var result = await _service.GetByIdAsync(1, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("CLM-000001", result.ClaimNumber);
        Assert.Equal("Amelia Costa", result.PatientName);
        Assert.Equal("Summit Health Plan", result.PayerName);
        Assert.Equal("Asha Biller", result.AssignedTo);
        Assert.Equal(SavedVersion, result.RowVersion);
        var denial = Assert.Single(result.Denials);
        Assert.Equal("CO-16", denial.ReasonCode);
        Assert.Equal("Pending", Assert.Single(denial.Appeals).Outcome);
    }

    [Fact]
    public async Task GetById_UnknownClaim_ReturnsNull()
    {
        Assert.Null(await _service.GetByIdAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_SavesASubmittedClaimWithNothingPaid()
    {
        var result = await _service.CreateAsync(ValidCreate, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal("Amelia Costa", result.Value!.PatientName);
        Assert.Equal(250.00m, result.Value.Balance);
        _database.Claims.Set.Verify(
            s => s.Add(It.Is<Claim>(c =>
                c.Status == ClaimStatuses.Submitted && c.PaidAmount == 0 && c.BilledAmount == 250.00m
                && c.Patient.PatientId == 1 && c.Payer.PayerId == 1 && c.AssignedToUser!.UserId == 1
                && c.ServiceDate == Today.AddDays(-5) && c.SubmittedDate == Today.AddDays(-2))),
            Times.Once);
        _database.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Create_SubmittedDateLeftOut_UsesTodayInIndia()
    {
        var result = await _service.CreateAsync(ValidCreate with { SubmittedDate = null }, CancellationToken.None);

        Assert.Equal(Today, result.Value!.SubmittedDate);
    }

    [Theory]
    [InlineData(99, 1, 1, "PatientId")]
    [InlineData(1, 99, 1, "PayerId")]
    [InlineData(1, 3, 1, "PayerId")] // Inactive
    [InlineData(1, 1, 99, "AssignedToUserId")]
    [InlineData(1, 1, 3, "AssignedToUserId")] // Inactive
    public async Task CreateAndUpdate_ReferenceThatCannotBeUsed_IsRefused(int patientId, int payerId, int userId, string field)
    {
        AddClaim(1);

        var created = await _service.CreateAsync(
            ValidCreate with { PatientId = patientId, PayerId = payerId, AssignedToUserId = userId }, CancellationToken.None);
        var updated = await _service.UpdateAsync(
            1, ValidUpdate with { PatientId = patientId, PayerId = payerId, AssignedToUserId = userId }, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, created.Status);
        Assert.Equal([field], created.FieldErrors!.Select(e => e.Field));
        Assert.Equal(ResultStatus.Invalid, updated.Status);
        Assert.Equal([field], updated.FieldErrors!.Select(e => e.Field));
        _database.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Create_SeveralUnknownReferences_AreAllReported()
    {
        var result = await _service.CreateAsync(
            ValidCreate with { PatientId = 99, PayerId = 99, AssignedToUserId = 99 }, CancellationToken.None);

        Assert.Equal(["AssignedToUserId", "PatientId", "PayerId"], result.FieldErrors!.Select(e => e.Field).Order());
    }

    [Fact]
    public async Task Create_UnexpectedDatabaseError_IsNotHidden()
    {
        _database.FailSaveWith(new DbUpdateException("Connection lost."));

        await Assert.ThrowsAsync<DbUpdateException>(() => _service.CreateAsync(ValidCreate, CancellationToken.None));
    }

    [Fact]
    public async Task Update_ChangesEveryField()
    {
        var claim = AddClaim(1);

        var result = await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal(2, claim.Patient.PatientId);
        Assert.Equal(2, claim.Payer.PayerId);
        Assert.Equal(2, claim.AssignedToUser!.UserId);
        Assert.Equal(Today.AddDays(-4), claim.ServiceDate);
        Assert.Equal(Today.AddDays(-1), claim.SubmittedDate);
        Assert.Equal(300.00m, claim.BilledAmount);
        Assert.NotEqual(default, claim.UpdatedAt);
        _database.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Update_ComparesTheClientsVersion()
    {
        var claim = AddClaim(1);

        await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);

        Assert.Equal(ClientVersion, VersionToCompare(claim));
    }

    [Fact]
    public async Task Delete_SubmittedClaim_IsRemoved()
    {
        var claim = AddClaim(1);

        var result = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal(ClientVersion, VersionToCompare(claim));
        _database.Claims.Set.Verify(s => s.Remove(claim), Times.Once);
        _database.VerifySaved(Times.Once());
    }

    [Theory]
    [InlineData(ClaimStatuses.Denied)]
    [InlineData(ClaimStatuses.Appealed)]
    [InlineData(ClaimStatuses.Paid)]
    [InlineData(ClaimStatuses.WrittenOff)]
    public async Task UpdateAndDelete_ClaimNoLongerSubmitted_AreRefused(string status)
    {
        AddClaim(1, status: status);

        var updated = await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);
        var deleted = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.NotSubmitted, updated.Status);
        Assert.Equal(ResultStatus.NotSubmitted, deleted.Status);
        _database.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAndDelete_UnknownClaim_ReturnNotFound()
    {
        var updated = await _service.UpdateAsync(99, ValidUpdate, ClientVersion, CancellationToken.None);
        var deleted = await _service.DeleteAsync(99, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.NotFound, updated.Status);
        Assert.Equal(ResultStatus.NotFound, deleted.Status);
        _database.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAndDelete_ChangedByAnotherUser_ReturnConflict()
    {
        AddClaim(1);
        _database.FailSaveWith(new DbUpdateConcurrencyException());

        var updated = await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);
        var deleted = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.ConcurrencyConflict, updated.Status);
        Assert.Equal(ResultStatus.ConcurrencyConflict, deleted.Status);
    }

    private Claim AddClaim(int id, int payerId = 1, string status = ClaimStatuses.Submitted, DateOnly? submitted = null)
    {
        var claim = new Claim
        {
            ClaimId = id,
            ClaimNumber = $"CLM-{id:D6}",
            PatientId = 1,
            Patient = _database.Patients.Rows[0],
            PayerId = payerId,
            Payer = _database.Payers.Rows.Single(p => p.PayerId == payerId),
            AssignedToUserId = 1,
            AssignedToUser = _database.Users.Rows[0],
            ServiceDate = Today.AddDays(-10),
            SubmittedDate = submitted ?? Today.AddDays(-3),
            BilledAmount = 250.00m,
            Status = status,
            RowVersion = SavedVersion,
        };

        _database.Claims.Rows.Add(claim);
        return claim;
    }

    private byte[] VersionToCompare(Claim claim) =>
        _database.Context.Entry(claim).Property(c => c.RowVersion).OriginalValue;

    private static Payer NewPayer(int id, string name, bool isActive) => new()
    {
        PayerId = id,
        PayerCode = $"P{id}",
        Name = name,
        PayerType = "Commercial",
        IsActive = isActive,
        RowVersion = SavedVersion,
    };
}
