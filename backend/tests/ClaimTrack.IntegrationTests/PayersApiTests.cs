using System.Net;
using System.Net.Http.Json;

using ClaimTrack.Contracts.Payers.Requests;
using ClaimTrack.Contracts.Payers.Responses;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.IntegrationTests;

/// <summary>Checks the payers API against a real database.</summary>
[Collection(ApiCollection.Name)]
public class PayersApiTests(ApiFixture api)
{
    // A payer from the seed data, which has patients and claims.
    private const string SeededPayerUrl = "/api/payers/1";

    [Fact]
    public async Task Create_ValidPayer_CanBeReadBack()
    {
        var (url, etag, created) = await CreateAsync("PCREATE", isActive: false);

        var response = await api.Client.GetAsync(url);
        var saved = await response.Content.ReadFromJsonAsync<PayerResponse>();

        Assert.Equal(etag, response.Headers.ETag!.ToString());
        Assert.Equal(created.Id, saved!.Id);
        Assert.Equal("PCREATE", saved.Code);
        Assert.Equal(60, saved.AppealWindowDays);
        Assert.False(saved.IsActive);
    }

    [Theory]
    [InlineData("summit", "A new name", "Code")] // the database ignores case
    [InlineData("PDUP", "Summit Health Plan", "Name")]
    public async Task Create_CodeOrNameInUse_Returns409ForThatField(string code, string name, string field)
    {
        var response = await api.SendAsync(
            HttpMethod.Post, "/api/payers", new CreatePayerRequest { Code = code, Name = name, Type = "Other" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([field], await InvalidFieldsAsync(response));
    }

    [Fact]
    public async Task Update_CurrentVersion_SavesAndReturnsNewVersion()
    {
        var (url, etag, _) = await CreateAsync("PUPDATE");

        var response = await api.SendAsync(HttpMethod.Put, url, Edit("PUPDATE", "Updated name"), etag);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(etag, response.Headers.ETag!.ToString());
        Assert.Equal("Updated name", (await api.Client.GetFromJsonAsync<PayerResponse>(url))!.Name);
    }

    [Fact]
    public async Task UpdateAndDelete_OldVersion_Return412AndChangeNothing()
    {
        var (url, oldEtag, _) = await CreateAsync("PSTALE");
        await api.SendAsync(HttpMethod.Put, url, Edit("PSTALE", "First edit"), oldEtag);

        var update = await api.SendAsync(HttpMethod.Put, url, Edit("PSTALE", "Second edit"), oldEtag);
        var delete = await api.SendAsync(HttpMethod.Delete, url, ifMatch: oldEtag);

        Assert.Equal(HttpStatusCode.PreconditionFailed, update.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, delete.StatusCode);
        Assert.Equal("First edit", (await api.Client.GetFromJsonAsync<PayerResponse>(url))!.Name);
    }

    [Fact]
    public async Task Update_CodeOfAnotherPayer_Returns409ForCode()
    {
        var (url, etag, _) = await CreateAsync("PTAKEN");

        var response = await api.SendAsync(HttpMethod.Put, url, Edit("SUMMIT", "Taken code"), etag);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["Code"], await InvalidFieldsAsync(response));
    }

    [Theory]
    [InlineData("  555-0199 ", "555-0199")]
    [InlineData("   ", null)]
    public async Task CreateAndUpdate_Phone_IsTrimmedAndBlankMeansNone(string phone, string? expected)
    {
        var response = await api.SendAsync(
            HttpMethod.Post, "/api/payers", new CreatePayerRequest { Code = "PPHONE", Name = "Phone payer", Type = "Other", Phone = phone });
        var created = await response.Content.ReadFromJsonAsync<PayerResponse>();
        var url = $"/api/payers/{created!.Id}";

        var update = await api.SendAsync(
            HttpMethod.Put, url, Edit("PPHONE", "Phone payer") with { Phone = phone }, response.Headers.ETag!.ToString());
        var saved = await update.Content.ReadFromJsonAsync<PayerResponse>();
        await api.SendAsync(HttpMethod.Delete, url, ifMatch: update.Headers.ETag!.ToString());

        Assert.Equal(expected, created.Phone);
        Assert.Equal(expected, saved!.Phone);
    }

    [Fact]
    public async Task Delete_UnusedPayer_RemovesIt()
    {
        var (url, etag, _) = await CreateAsync("PDELETE");

        var response = await api.SendAsync(HttpMethod.Delete, url, ifMatch: etag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Delete_PayerWithPatientsAndClaims_Returns409AndKeepsIt()
    {
        var etag = (await api.Client.GetAsync(SeededPayerUrl)).Headers.ETag!.ToString();

        var response = await api.SendAsync(HttpMethod.Delete, SeededPayerUrl, ifMatch: etag);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.Client.GetAsync(SeededPayerUrl)).StatusCode);
    }

    private async Task<(string Url, string ETag, PayerResponse Payer)> CreateAsync(string code, bool isActive = true)
    {
        var response = await api.SendAsync(
            HttpMethod.Post,
            "/api/payers",
            new CreatePayerRequest { Code = code, Name = $"Payer {code}", Type = "Other", IsActive = isActive });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payer = await response.Content.ReadFromJsonAsync<PayerResponse>();
        return ($"/api/payers/{payer!.Id}", response.Headers.ETag!.ToString(), payer);
    }

    private static UpdatePayerRequest Edit(string code, string name) =>
        new() { Code = code, Name = name, Type = "Other", AppealWindowDays = 30, IsActive = true };

    private static async Task<string[]> InvalidFieldsAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys.Order().ToArray();
}
