using System.Net;
using System.Net.Http.Json;

using ClaimTrack.Contracts.Claims.Requests;
using ClaimTrack.Contracts.Claims.Responses;
using ClaimTrack.Contracts.Common;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.IntegrationTests;

/// <summary>Checks the claims API against a real database.</summary>
[Collection(ApiCollection.Name)]
public class ClaimsApiTests(ApiFixture api)
{
    // Patient 1, payer 1 and user 1 come from the seed data.
    private static readonly CreateClaimRequest ValidCreate = new()
    {
        PatientId = 1,
        PayerId = 1,
        AssignedToUserId = 1,
        ServiceDate = ApiFixture.Today.AddDays(-5),
        BilledAmount = 250.00m
    };

    private static readonly UpdateClaimRequest ValidUpdate = new()
    {
        PatientId = 2,
        PayerId = 2,
        AssignedToUserId = 3,
        ServiceDate = ApiFixture.Today.AddDays(-4),
        SubmittedDate = ApiFixture.Today.AddDays(-3),
        BilledAmount = 300.50m
    };

    [Fact]
    public async Task Create_ValidClaim_IsSubmittedTodayWithNothingPaid()
    {
        var (url, etag, created) = await CreateAsync();

        var response = await api.Client.GetAsync(url);
        var saved = await response.Content.ReadFromJsonAsync<ClaimResponse>();

        Assert.Equal(etag, response.Headers.ETag!.ToString());
        Assert.Equal(created.ClaimNumber, saved!.ClaimNumber);
        Assert.Equal("Submitted", saved.Status);
        Assert.Equal(ApiFixture.Today, saved.SubmittedDate);
        Assert.Equal(0, saved.PaidAmount);
        Assert.Equal(250.00m, saved.Balance);
    }

    [Fact]
    public async Task Create_TwoClaims_GetConsecutiveNumbers()
    {
        var (_, _, first) = await CreateAsync();
        var (_, _, second) = await CreateAsync();

        Assert.Matches(@"^CLM-\d{6}$", first.ClaimNumber);
        Assert.Equal(int.Parse(first.ClaimNumber[4..]) + 1, int.Parse(second.ClaimNumber[4..]));
    }

    [Fact]
    public async Task Create_MissingAndWrongValues_ReturnsAnErrorForEach()
    {
        var request = new CreateClaimRequest
        {
            ServiceDate = ApiFixture.Today,
            SubmittedDate = ApiFixture.Today.AddDays(-1),
            BilledAmount = -5
        };

        var response = await api.SendAsync(HttpMethod.Post, "/api/claims", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ["AssignedToUserId", "BilledAmount", "PatientId", "PayerId", "SubmittedDate"],
            await InvalidFieldsAsync(response));
    }

    [Theory]
    [InlineData("""{ "serviceDate": "15/12/2026" }""", "ServiceDate", "The value is not valid.")]
    [InlineData("""{ "billedAmount": "abc" }""", "BilledAmount", "The value is not valid.")]
    [InlineData("""{ "patientId": 1, """, "", "The request body is not valid JSON.")]
    [InlineData("not json", "", "The request body is not valid JSON.")]
    public async Task Create_UnreadableJson_NamesTheFieldWithoutInternalDetails(string json, string field, string message)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await api.Client.PostAsync("/api/claims", content);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = Assert.Single(problem!.Errors);
        Assert.Equal(field, error.Key);
        Assert.Equal([message], error.Value);
    }

    [Fact]
    public async Task CreateAndUpdate_UnknownIds_ReturnAnErrorForEach()
    {
        var (url, etag, _) = await CreateAsync();

        var create = await api.SendAsync(
            HttpMethod.Post, "/api/claims", ValidCreate with { PatientId = 0, PayerId = 0, AssignedToUserId = 0 });
        var update = await api.SendAsync(
            HttpMethod.Put, url, ValidUpdate with { PatientId = 0, PayerId = 0, AssignedToUserId = 0 }, etag);

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.Equal(["AssignedToUserId", "PatientId", "PayerId"], await InvalidFieldsAsync(create));
        Assert.Equal(["AssignedToUserId", "PatientId", "PayerId"], await InvalidFieldsAsync(update));
    }

    [Fact]
    public async Task Create_InactivePayerAndUser_ReturnsAnErrorForEach()
    {
        await api.ExecuteAsync("""
            INSERT dbo.Payers (PayerCode, Name, PayerType, IsActive) VALUES ('CINACTIVE', N'Inactive payer', 'Other', 0);
            INSERT dbo.Users (UserName, DisplayName, PasswordHash, Role, IsActive) VALUES ('cinactive', N'Inactive user', 'x', 'Biller', 0);
            """);
        var payerId = await ScalarAsync("SELECT PayerId FROM dbo.Payers WHERE PayerCode = 'CINACTIVE'");
        var userId = await ScalarAsync("SELECT UserId FROM dbo.Users WHERE UserName = 'cinactive'");

        var response = await api.SendAsync(
            HttpMethod.Post, "/api/claims", ValidCreate with { PayerId = payerId, AssignedToUserId = userId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["AssignedToUserId", "PayerId"], await InvalidFieldsAsync(response));
    }

    [Fact]
    public async Task Update_CurrentVersion_SavesEveryValueAndReturnsNewVersion()
    {
        var (url, etag, _) = await CreateAsync();

        var response = await api.SendAsync(HttpMethod.Put, url, ValidUpdate, etag);
        var saved = await api.Client.GetFromJsonAsync<ClaimResponse>(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(etag, response.Headers.ETag!.ToString());
        Assert.Equal(ValidUpdate.PatientId, saved!.PatientId);
        Assert.Equal(ValidUpdate.PayerId, saved.PayerId);
        Assert.Equal(ValidUpdate.AssignedToUserId, saved.AssignedToUserId);
        Assert.Equal(ValidUpdate.ServiceDate, saved.ServiceDate);
        Assert.Equal(ValidUpdate.SubmittedDate, saved.SubmittedDate);
        Assert.Equal(ValidUpdate.BilledAmount, saved.BilledAmount);
    }

    [Fact]
    public async Task UpdateAndDelete_OldVersion_Return412AndChangeNothing()
    {
        var (url, oldEtag, _) = await CreateAsync();
        await api.SendAsync(HttpMethod.Put, url, ValidUpdate, oldEtag);

        var update = await api.SendAsync(HttpMethod.Put, url, ValidUpdate with { BilledAmount = 999 }, oldEtag);
        var delete = await api.SendAsync(HttpMethod.Delete, url, ifMatch: oldEtag);

        Assert.Equal(HttpStatusCode.PreconditionFailed, update.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, delete.StatusCode);
        Assert.Equal(ValidUpdate.BilledAmount, (await api.Client.GetFromJsonAsync<ClaimResponse>(url))!.BilledAmount);
    }

    [Fact]
    public async Task UpdateAndDelete_NoIfMatch_Return428()
    {
        var (url, _, _) = await CreateAsync();

        Assert.Equal(HttpStatusCode.PreconditionRequired, (await api.SendAsync(HttpMethod.Put, url, ValidUpdate)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await api.SendAsync(HttpMethod.Delete, url)).StatusCode);
    }

    [Theory]
    [InlineData("Denied")]
    [InlineData("Appealed")]
    [InlineData("Paid")]
    [InlineData("WrittenOff")]
    public async Task UpdateAndDelete_NotSubmitted_Return409(string status)
    {
        var (url, _, claim) = await CreateAsync();
        await api.ExecuteAsync($"UPDATE dbo.Claims SET Status = '{status}' WHERE ClaimId = {claim.Id}");
        var etag = (await api.Client.GetAsync(url)).Headers.ETag!.ToString();

        var update = await api.SendAsync(HttpMethod.Put, url, ValidUpdate, etag);
        var delete = await api.SendAsync(HttpMethod.Delete, url, ifMatch: etag);

        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
    }

    [Fact]
    public async Task Delete_CurrentVersion_RemovesTheClaim()
    {
        var (url, etag, _) = await CreateAsync();

        var response = await api.SendAsync(HttpMethod.Delete, url, ifMatch: etag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.SendAsync(HttpMethod.Put, url, ValidUpdate, etag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.SendAsync(HttpMethod.Delete, url, ifMatch: etag)).StatusCode);
    }

    [Fact]
    public async Task List_FilteredPages_DoNotOverlapAndMatchTheFilter()
    {
        const string Query = "/api/claims?status=Paid&payerId=3&pageSize=5&page=";

        var first = await api.Client.GetFromJsonAsync<PagedResult<ClaimListItem>>(Query + 1);
        var second = await api.Client.GetFromJsonAsync<PagedResult<ClaimListItem>>(Query + 2);
        var expectedCount = await ScalarAsync("SELECT COUNT(*) FROM dbo.Claims WHERE Status = 'Paid' AND PayerId = 3");

        var claims = first!.Items.Concat(second!.Items).ToList();
        Assert.Equal(expectedCount, first.TotalCount);
        Assert.Equal(10, claims.Select(c => c.Id).Distinct().Count());
        Assert.All(claims, c => Assert.Equal(("Paid", "Northstar Mutual"), (c.Status, c.PayerName)));
        Assert.Equal(claims.OrderByDescending(c => c.SubmittedDate).ThenByDescending(c => c.Id), claims);
    }

    [Theory]
    [InlineData("Submitted")]
    [InlineData("Denied")]
    [InlineData("Appealed")]
    [InlineData("Paid")]
    [InlineData("WrittenOff")]
    public async Task List_Balance_MatchesTheClaimDetail(string status)
    {
        var (url, _, claim) = await CreateAsync();
        await api.ExecuteAsync($"UPDATE dbo.Claims SET Status = '{status}', PaidAmount = 50 WHERE ClaimId = {claim.Id}");

        var row = await FindInListAsync(claim.Id, status);
        var detail = await api.Client.GetFromJsonAsync<ClaimResponse>(url);

        Assert.Equal(detail!.Balance, row.Balance);
    }

    [Fact]
    public async Task List_RowVersion_IsAcceptedUntilTheClaimChanges()
    {
        var (url, _, claim) = await CreateAsync();
        var row = await FindInListAsync(claim.Id, "Submitted");
        var ifMatch = $"\"{Convert.ToBase64String(row.RowVersion)}\"";

        var first = await api.SendAsync(HttpMethod.Put, url, ValidUpdate, ifMatch);
        var second = await api.SendAsync(HttpMethod.Put, url, ValidUpdate, ifMatch);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, second.StatusCode);
    }

    /// <summary>Looks through every page, because other tests and the seed data add claims too.</summary>
    private async Task<ClaimListItem> FindInListAsync(int id, string status)
    {
        for (var page = 1; ; page++)
        {
            var result = await api.Client.GetFromJsonAsync<PagedResult<ClaimListItem>>($"/api/claims?status={status}&pageSize=100&page={page}");
            Assert.NotEmpty(result!.Items);

            if (result.Items.SingleOrDefault(c => c.Id == id) is { } row)
            {
                return row;
            }
        }
    }

    private async Task<(string Url, string ETag, ClaimResponse Claim)> CreateAsync()
    {
        var response = await api.SendAsync(HttpMethod.Post, "/api/claims", ValidCreate);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var claim = await response.Content.ReadFromJsonAsync<ClaimResponse>();
        return ($"/api/claims/{claim!.Id}", response.Headers.ETag!.ToString(), claim);
    }

    private async Task<int> ScalarAsync(string sql)
    {
        await using var connection = await api.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<string[]> InvalidFieldsAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys.Order().ToArray();
}
