using ClaimTrack.Data;
using ClaimTrack.Data.Entities;

using Microsoft.EntityFrameworkCore;

using MockQueryable.Moq;

using Moq;

namespace ClaimTrack.UnitTests.Common;

/// <summary>
/// A ClaimTrackContext with mocked tables and saves, so services run without a database.
/// Change tracking is real, so tests can check which row version a save would compare.
/// </summary>
/// <remarks>Queries run in memory. They don't show that EF Core can turn a query into SQL.</remarks>
internal sealed class MockDatabase
{
    private readonly Mock<ClaimTrackContext> _context;

    public MockDatabase()
    {
        // The options are needed to build the model. Nothing connects, because every table and save is mocked.
        var options = new DbContextOptionsBuilder<ClaimTrackContext>().UseSqlServer("Server=not-used").Options;
        _context = new Mock<ClaimTrackContext>(options) { CallBase = true };

        Payers = AddTable(c => c.Payers, p => p.PayerId);
        Patients = AddTable(c => c.Patients, p => p.PatientId);
        Users = AddTable(c => c.Users, u => u.UserId);
        Claims = AddTable(c => c.Claims, c => c.ClaimId);

        _context.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    public ClaimTrackContext Context => _context.Object;

    public MockTable<Payer> Payers { get; }

    public MockTable<Patient> Patients { get; }

    public MockTable<User> Users { get; }

    public MockTable<Claim> Claims { get; }

    /// <summary>Makes the next save fail.</summary>
    public void FailSaveWith(Exception exception) =>
        _context.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(exception);

    public void VerifySaved(Times times) =>
        _context.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), times);

    private MockTable<T> AddTable<T>(System.Linq.Expressions.Expression<Func<ClaimTrackContext, DbSet<T>>> table, Func<T, int> getId)
        where T : class
    {
        var rows = new List<T>();
        var set = rows.BuildMockDbSet();

        // Like EF Core, a found row is tracked.
        set.Setup(s => s.FindAsync(It.IsAny<object?[]?>(), It.IsAny<CancellationToken>()))
            .Returns((object?[]? key, CancellationToken _) =>
            {
                var row = rows.SingleOrDefault(r => getId(r) == (int)key![0]!);

                if (row is not null && Context.Entry(row).State == EntityState.Detached)
                {
                    Context.Attach(row);
                }

                return ValueTask.FromResult(row);
            });

        _context.Setup(table).Returns(set.Object);
        return new MockTable<T>(rows, set);
    }
}

/// <summary>One mocked table: the rows it holds, and the mock that records what was added and removed.</summary>
internal sealed record MockTable<T>(List<T> Rows, Mock<DbSet<T>> Set)
    where T : class;
