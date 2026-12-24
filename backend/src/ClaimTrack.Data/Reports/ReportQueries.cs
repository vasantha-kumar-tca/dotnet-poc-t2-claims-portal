using System.Data;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ClaimTrack.Data.Reports;

/// <summary>Runs the report stored procedures with Dapper.</summary>
public class ReportQueries : IReportQueries
{
    private readonly string _connectionString;

    public ReportQueries(IOptions<DatabaseOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DenialRateRow>> GetDenialRateByPayerAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);

        var command = new CommandDefinition(
            "dbo.usp_Report_DenialRateByPayer",
            new { FromDate = fromDate, ToDate = toDate },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var rows = await connection.QueryAsync<DenialRateRow>(command);
        return rows.AsList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ArAgingRow>> GetArAgingAsync(DateOnly asOfDate, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);

        var command = new CommandDefinition(
            "dbo.usp_Report_ArAging",
            new { AsOfDate = asOfDate },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var rows = await connection.QueryAsync<ArAgingRow>(command);
        return rows.AsList();
    }
}
