using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SupportDesk.Api.Data;
using SupportDesk.Api.Models;
using SupportDesk.Api.Services;

namespace SupportDesk.Tests;

/// <summary>Tests the ticket rules against a real, in-memory SQLite database.</summary>
public sealed class TicketServiceTests : IDisposable
{
    // The in-memory database lives for as long as this connection stays open.
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _service = new TicketService(_db, _clock);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Task<Ticket> NewTicket(string title = "App crashes", TicketPriority priority = TicketPriority.Normal) =>
        _service.CreateAsync(new CreateTicketRequest
        {
            Title = title, Description = "It closes when I open the menu.",
            CustomerEmail = "ana@example.com", Priority = priority,
        });

    [Fact]
    public async Task A_new_ticket_starts_open_with_the_current_time()
    {
        var ticket = await NewTicket();

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(_clock.Now.UtcDateTime, ticket.CreatedAt);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public async Task An_open_ticket_cannot_jump_straight_to_resolved()
    {
        var ticket = await NewTicket();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved));
    }

    [Fact]
    public async Task Reopening_a_ticket_clears_its_resolved_time()
    {
        var ticket = await NewTicket();
        await _service.ChangeStatusAsync(ticket.Id, TicketStatus.InProgress);
        await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved);
        Assert.NotNull(ticket.ResolvedAt);

        var reopened = await _service.ChangeStatusAsync(ticket.Id, TicketStatus.InProgress);

        Assert.Null(reopened!.ResolvedAt);
    }

    [Fact]
    public async Task The_list_can_be_filtered_by_status_priority_and_title()
    {
        await NewTicket("Payment failed", TicketPriority.High);
        await NewTicket("Payment page is slow");
        var started = await NewTicket("Cannot log in", TicketPriority.High);
        await _service.ChangeStatusAsync(started.Id, TicketStatus.InProgress);

        var openHighPayments = await _service.ListAsync(TicketStatus.Open, TicketPriority.High, "payment");

        Assert.Equal("Payment failed", Assert.Single(openHighPayments).Title);
    }

    [Fact]
    public async Task Stats_count_each_status_and_average_the_resolution_time()
    {
        await NewTicket("Still open");
        foreach (var hours in new[] { 2, 4 })
        {
            var ticket = await NewTicket($"Takes {hours} hours");
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.InProgress);
            _clock.Now += TimeSpan.FromHours(hours);
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved);
        }

        var stats = await _service.GetStatsAsync();

        Assert.Equal(new TicketStats(Open: 1, InProgress: 0, Resolved: 2, AverageHoursToResolve: 3), stats);
    }

    [Fact]
    public async Task Commenting_on_a_missing_ticket_returns_null()
    {
        Assert.Null(await _service.AddCommentAsync(999, "Hello?"));
    }

    /// <summary>A clock the tests can move, so no test has to wait or depend on today's date.</summary>
    private sealed class FakeClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
