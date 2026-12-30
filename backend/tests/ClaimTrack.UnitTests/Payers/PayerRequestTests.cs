using System.ComponentModel.DataAnnotations;

using ClaimTrack.Contracts.Payers.Requests;

namespace ClaimTrack.UnitTests.Payers;

/// <summary>Checks the validation rules on the payer requests.</summary>
public class PayerRequestTests
{
    private static readonly CreatePayerRequest ValidCreate = new()
    {
        Code = "DEMO",
        Name = "Demo Health Plan",
        Type = "Commercial",
    };

    [Fact]
    public void Create_ValidRequest_HasNoErrors()
    {
        Assert.Empty(InvalidFields(ValidCreate));
    }

    [Fact]
    public void Create_OptionalFieldsLeftOut_UsesDefaults()
    {
        Assert.Equal(60, ValidCreate.AppealWindowDays);
        Assert.True(ValidCreate.IsActive);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(365)]
    public void Create_AppealWindowAtLimit_IsValid(short days)
    {
        Assert.Empty(InvalidFields(ValidCreate with { AppealWindowDays = days }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void Create_AppealWindowOutOfRange_IsInvalid(short days)
    {
        Assert.Equal(["AppealWindowDays"], InvalidFields(ValidCreate with { AppealWindowDays = days }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABCDEFGHIJK")]
    public void Create_CodeMissingOrTooLong_IsInvalid(string code)
    {
        Assert.Equal(["Code"], InvalidFields(ValidCreate with { Code = code }));
    }

    [Fact]
    public void CodeAndPhone_CharactersTheDatabaseCannotStore_AreInvalid()
    {
        var update = new UpdatePayerRequest
        {
            Code = "日本",
            Name = "Demo Health Plan",
            Type = "Commercial",
            Phone = "☎ 555-0199",
            AppealWindowDays = 60,
            IsActive = true
        };

        Assert.Equal(["Code", "Phone"], InvalidFields(ValidCreate with { Code = "日本", Phone = "☎ 555-0199" }));
        Assert.Equal(["Code", "Phone"], InvalidFields(update));
    }

    [Fact]
    public void Create_CodeAndPhoneWithSymbols_AreValid()
    {
        Assert.Empty(InvalidFields(ValidCreate with { Code = "BC/BS-1 A", Phone = "+1 (555) 010-1 x2" }));
    }

    [Fact]
    public void Create_UnknownType_IsInvalid()
    {
        Assert.Equal(["Type"], InvalidFields(ValidCreate with { Type = "Dental" }));
    }

    [Fact]
    public void Update_RequiredValuesLeftOut_AreInvalid()
    {
        var request = new UpdatePayerRequest { Code = "DEMO", Name = "Demo Health Plan", Type = "Commercial" };

        Assert.Equal(["AppealWindowDays", "IsActive"], InvalidFields(request));
    }

    private static string[] InvalidFields(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).Distinct().Order().ToArray();
    }
}
