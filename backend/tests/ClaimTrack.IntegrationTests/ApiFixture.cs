using System.Net.Http.Json;

using ClaimTrack.Data;
using ClaimTrack.Services.Common;
using ClaimTrack.Web.Controllers;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClaimTrack.IntegrationTests;

/// <summary>Shares one database and one running API between the API tests, which then run one at a time.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "API";
}

/// <summary>Runs the API against a temporary database built from the scripts in db/, and drops it at the end.</summary>
public class ApiFixture : IAsyncLifetime
{
    // The random name means the tests can never build in, or drop, a database that already exists.
    private readonly string _databaseName = $"ClaimTrackTests_{Guid.NewGuid():N}";
    private readonly string _server = Environment.GetEnvironmentVariable("CLAIMTRACK_TEST_SERVER") ?? @"(localdb)\MSSQLLocalDB";

    private WebApplicationFactory<ClaimsController>? _factory;
    private bool _databaseCreated;

    /// <summary>Today in the API. The clock reads 1:00 AM on this day in India, which is still the day before in UTC.</summary>
    public static DateOnly Today { get; } = new(2026, 6, 15);

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        try
        {
            await BuildDatabaseAsync();
            StartApi();
        }
        catch
        {
            // xUnit doesn't call DisposeAsync when this method fails.
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();

        if (_databaseCreated)
        {
            await ExecuteAsync("master", $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}];");
            _databaseCreated = false;
        }
    }

    /// <summary>Runs SQL in the test database, for states the API can't create yet.</summary>
    public Task ExecuteAsync(string sql) => ExecuteAsync(_databaseName, sql);

    /// <summary>Opens a connection to the test database.</summary>
    public async Task<SqlConnection> OpenConnectionAsync()
    {
        var connection = new SqlConnection(ConnectionString(_databaseName));
        await connection.OpenAsync();
        return connection;
    }

    /// <summary>Sends a request with an optional JSON body and If-Match header.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, string? ifMatch = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        if (ifMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        }

        return await Client.SendAsync(request);
    }

    private async Task BuildDatabaseAsync()
    {
        var scripts = FindScriptsFolder();

        await ExecuteAsync("master", $"CREATE DATABASE [{_databaseName}];");
        _databaseCreated = true;

        // run-all.sql names the real database, so only its list of files is used.
        var files = File.ReadLines(Path.Combine(scripts, "run-all.sql"))
            .Where(line => line.StartsWith(":r "))
            .Select(line => line[3..].Trim());

        await using var connection = await OpenConnectionAsync();

        foreach (var file in files)
        {
            foreach (var batch in ReadBatches(Path.Combine(scripts, file)))
            {
                await using var command = new SqlCommand(batch, connection);
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    private void StartApi()
    {
        _factory = new WebApplicationFactory<ClaimsController>().WithWebHostBuilder(builder =>
        {
            // Not Development, so appsettings.Development.json and its connection string are never loaded.
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:ClaimTrack", ConnectionString(_databaseName));
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FixedClock()));
        });

        var connectionString = _factory.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString;

        if (new SqlConnectionStringBuilder(connectionString).InitialCatalog != _databaseName)
        {
            throw new InvalidOperationException("The API isn't using the test database, so the tests were stopped.");
        }

        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    private async Task ExecuteAsync(string database, string sql)
    {
        await using var connection = new SqlConnection(ConnectionString(database));
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private string ConnectionString(string database) => new SqlConnectionStringBuilder
    {
        DataSource = _server,
        InitialCatalog = database,
        IntegratedSecurity = true,
        TrustServerCertificate = true
    }.ConnectionString;

    /// <summary>Splits a script at its GO lines, which are a sqlcmd command and not SQL.</summary>
    private static IEnumerable<string> ReadBatches(string path)
    {
        var batch = new List<string>();

        foreach (var line in File.ReadLines(path).Append("GO"))
        {
            if (line.Trim() != "GO")
            {
                batch.Add(line);
                continue;
            }

            if (batch.Any(l => !string.IsNullOrWhiteSpace(l)))
            {
                yield return string.Join('\n', batch);
            }

            batch.Clear();
        }
    }

    private static string FindScriptsFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var scripts = Path.Combine(folder.FullName, "db");

            if (File.Exists(Path.Combine(scripts, "run-all.sql")))
            {
                return scripts;
            }
        }

        throw new DirectoryNotFoundException("The db folder was not found above the test output folder.");
    }

    private sealed class FixedClock() : BusinessTimeProvider(TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"))
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 6, 14, 19, 30, 0, TimeSpan.Zero);
    }
}
