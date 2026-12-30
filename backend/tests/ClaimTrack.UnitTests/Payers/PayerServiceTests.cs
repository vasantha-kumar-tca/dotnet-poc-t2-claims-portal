using ClaimTrack.Contracts.Payers.Requests;
using ClaimTrack.Data.Entities;
using ClaimTrack.Services.Common;
using ClaimTrack.Services.Payers;
using ClaimTrack.UnitTests.Common;

using Microsoft.EntityFrameworkCore;

using Moq;

namespace ClaimTrack.UnitTests.Payers;

/// <summary>Checks the payer rules that need the database, using a mocked one.</summary>
public class PayerServiceTests
{
    private static readonly byte[] SavedVersion = [0, 0, 0, 0, 0, 0, 0, 2];

    // An older version than the saved one, so a test can tell which of the two was used.
    private static readonly byte[] ClientVersion = [0, 0, 0, 0, 0, 0, 0, 1];

    private static readonly CreatePayerRequest ValidCreate = new()
    {
        Code = "DEMO",
        Name = "Demo Health Plan",
        Type = "Commercial",
        Phone = "555-0199",
        AppealWindowDays = 90,
    };

    private static readonly UpdatePayerRequest ValidUpdate = new()
    {
        Code = "SUMMIT2",
        Name = "Summit Health Plan 2",
        Type = "Medicare",
        Phone = "555-0111",
        AppealWindowDays = 120,
        IsActive = false,
    };

    private readonly MockDatabase _database = new();
    private readonly PayerService _service;

    public PayerServiceTests()
    {
        _database.Payers.Rows.Add(NewPayer(1, "SUMMIT", "Summit Health Plan", isActive: true));
        _database.Payers.Rows.Add(NewPayer(2, "BLUERV", "Blue River Insurance", isActive: false));
        _service = new PayerService(_database.Context);
    }

    [Fact]
    public async Task GetAll_ReturnsEveryPayerInNameOrder()
    {
        var payers = await _service.GetAllAsync(activeOnly: false, CancellationToken.None);

        Assert.Equal(["BLUERV", "SUMMIT"], payers.Select(p => p.Code));
    }

    [Fact]
    public async Task GetAll_ActiveOnly_LeavesOutInactivePayers()
    {
        var payers = await _service.GetAllAsync(activeOnly: true, CancellationToken.None);

        Assert.Equal(["SUMMIT"], payers.Select(p => p.Code));
    }

    [Fact]
    public async Task GetById_ReturnsThePayerWithItsVersion()
    {
        var payer = await _service.GetByIdAsync(1, CancellationToken.None);

        Assert.NotNull(payer);
        Assert.Equal("SUMMIT", payer.Code);
        Assert.Equal(SavedVersion, payer.RowVersion);
    }

    [Fact]
    public async Task GetById_UnknownPayer_ReturnsNull()
    {
        Assert.Null(await _service.GetByIdAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_SavesThePayer()
    {
        var result = await _service.CreateAsync(ValidCreate, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal("DEMO", result.Value!.Code);
        _database.Payers.Set.Verify(
            s => s.Add(It.Is<Payer>(p =>
                p.PayerCode == "DEMO" && p.Name == "Demo Health Plan" && p.PayerType == "Commercial"
                && p.Phone == "555-0199" && p.AppealWindowDays == 90 && p.IsActive)),
            Times.Once);
        _database.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Create_TrimsTextAndSavesABlankPhoneAsNull()
    {
        var result = await _service.CreateAsync(
            ValidCreate with { Code = " DEMO ", Name = " Demo Health Plan ", Phone = "  " }, CancellationToken.None);

        Assert.Equal("DEMO", result.Value!.Code);
        Assert.Equal("Demo Health Plan", result.Value.Name);
        Assert.Null(result.Value.Phone);
    }

    [Theory]
    [InlineData("SUMMIT", "Demo Health Plan", "Code")]
    [InlineData(" SUMMIT ", "Demo Health Plan", "Code")]
    [InlineData("DEMO", "Summit Health Plan", "Name")]
    public async Task Create_CodeOrNameTaken_IsRefused(string code, string name, string field)
    {
        var result = await _service.CreateAsync(ValidCreate with { Code = code, Name = name }, CancellationToken.None);

        Assert.Equal(ResultStatus.Duplicate, result.Status);
        Assert.Equal([field], result.FieldErrors!.Select(e => e.Field));
        _database.VerifySaved(Times.Never());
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
        var payer = _database.Payers.Rows[0];

        var result = await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal("SUMMIT2", payer.PayerCode);
        Assert.Equal("Summit Health Plan 2", payer.Name);
        Assert.Equal("Medicare", payer.PayerType);
        Assert.Equal("555-0111", payer.Phone);
        Assert.Equal(120, payer.AppealWindowDays);
        Assert.False(payer.IsActive);
        Assert.NotEqual(default, payer.UpdatedAt);
        _database.VerifySaved(Times.Once());
    }

    [Fact]
    public async Task Update_ComparesTheClientsVersion()
    {
        await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);

        Assert.Equal(ClientVersion, VersionToCompare());
    }

    [Fact]
    public async Task Update_KeepingItsOwnCodeAndName_IsAllowed()
    {
        var result = await _service.UpdateAsync(
            1, ValidUpdate with { Code = "SUMMIT", Name = "Summit Health Plan" }, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
    }

    [Theory]
    [InlineData("BLUERV", "Summit Health Plan", "Code")]
    [InlineData("SUMMIT", "Blue River Insurance", "Name")]
    public async Task Update_CodeOrNameOfAnotherPayer_IsRefused(string code, string name, string field)
    {
        var result = await _service.UpdateAsync(
            1, ValidUpdate with { Code = code, Name = name }, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Duplicate, result.Status);
        Assert.Equal([field], result.FieldErrors!.Select(e => e.Field));
        _database.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task Delete_PayerNotInUse_IsRemoved()
    {
        var result = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal(ClientVersion, VersionToCompare());
        _database.Payers.Set.Verify(s => s.Remove(_database.Payers.Rows[0]), Times.Once);
        _database.VerifySaved(Times.Once());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_PayerWithAPatientOrClaim_IsRefused(bool hasPatient)
    {
        if (hasPatient)
        {
            _database.Patients.Rows.Add(new Patient { PatientId = 1, PayerId = 1 });
        }
        else
        {
            _database.Claims.Rows.Add(new Claim { ClaimId = 1, PayerId = 1 });
        }

        var result = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.InUse, result.Status);
        _database.VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAndDelete_UnknownPayer_ReturnNotFound()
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
        _database.FailSaveWith(new DbUpdateConcurrencyException());

        var updated = await _service.UpdateAsync(1, ValidUpdate, ClientVersion, CancellationToken.None);
        var deleted = await _service.DeleteAsync(1, ClientVersion, CancellationToken.None);

        Assert.Equal(ResultStatus.ConcurrencyConflict, updated.Status);
        Assert.Equal(ResultStatus.ConcurrencyConflict, deleted.Status);
    }

    private byte[] VersionToCompare() =>
        _database.Context.Entry(_database.Payers.Rows[0]).Property(p => p.RowVersion).OriginalValue;

    private static Payer NewPayer(int id, string code, string name, bool isActive) => new()
    {
        PayerId = id,
        PayerCode = code,
        Name = name,
        PayerType = "Commercial",
        AppealWindowDays = 60,
        IsActive = isActive,
        RowVersion = SavedVersion,
    };
}
