using System.Diagnostics;
using CodingChallenge.Api.Data;
using CodingChallenge.Api.Managers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CodingChallenge.Tests.Managers;

/// <summary>Runs pagination against a real SQLite database, so the generated SQL is tested too.</summary>
[TestFixture]
public class ComponentManagerSqliteTests
{
    private const int ComponentCount = 50_000;

    private SqliteConnection _connection = null!;
    private AppDbContext _context = null!;
    private ComponentManager _sut = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        // An in-memory SQLite database exists as long as its connection is open.
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
        _context.Database.ExecuteSql($"""
            WITH RECURSIVE numbers(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM numbers WHERE n < {ComponentCount})
            INSERT INTO Components (Id, Name, Quantity) SELECT n, 'Component ' || n, 1 FROM numbers
            """);

        _sut = new ComponentManager(_context);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [TestCase(1, 1)]
    [TestCase(1000, 49_951)]
    [Category("Performance")]
    public async Task GetAllAsync_ReturnsPageOf50kComponentsWithinTwoSeconds(int page, int expectedFirstId)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = await _sut.GetAllAsync(page, pageSize: 50);
        stopwatch.Stop();

        Assert.That(result.Items.Select(c => c.Id), Is.EqualTo(Enumerable.Range(expectedFirstId, 50)));
        Assert.That(result.TotalCount, Is.EqualTo(ComponentCount));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(2000));
    }

    [Test]
    public async Task SearchAsync_FiltersBeforePaging()
    {
        var result = await _sut.SearchAsync("Component 4999", page: 2, pageSize: 5);

        // Matches: 4999 and 49990 to 49999.
        Assert.That(result.TotalCount, Is.EqualTo(11));
        Assert.That(result.Items.Select(c => c.Id), Is.EqualTo(Enumerable.Range(49_994, 5)));
    }
}
