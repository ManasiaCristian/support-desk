using Microsoft.EntityFrameworkCore;
using SupportDesk.Api.Data;
using SupportDesk.Api.Models;

namespace SupportDesk.Api.Services;

/// <summary>All ticket rules live here, so the controller only deals with HTTP.</summary>
public class TicketService(AppDbContext db, TimeProvider clock)
{
    // Which status may follow which. A resolved ticket can be reopened,
    // but an open ticket cannot jump straight to resolved.
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedMoves = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress],
        [TicketStatus.InProgress] = [TicketStatus.Open, TicketStatus.Resolved],
        [TicketStatus.Resolved] = [TicketStatus.InProgress],
    };

    public Task<List<Ticket>> ListAsync(TicketStatus? status, TicketPriority? priority, string? search)
    {
        IQueryable<Ticket> query = db.Tickets.AsNoTracking();

        if (status is not null) query = query.Where(t => t.Status == status);
        if (priority is not null) query = query.Where(t => t.Priority == priority);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(t => EF.Functions.Like(t.Title, $"%{search}%"));

        return query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).ToListAsync();
    }

    public Task<Ticket?> GetAsync(int id) =>
        db.Tickets.Include(t => t.Comments).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<Ticket> CreateAsync(CreateTicketRequest request)
    {
        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CustomerEmail = request.CustomerEmail.Trim(),
            Priority = request.Priority,
            CreatedAt = Now(),
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket;
    }

    /// <exception cref="InvalidOperationException">The move is not allowed.</exception>
    public async Task<Ticket?> ChangeStatusAsync(int id, TicketStatus next)
    {
        var ticket = await GetAsync(id);
        if (ticket is null || ticket.Status == next) return ticket;

        if (!AllowedMoves[ticket.Status].Contains(next))
            throw new InvalidOperationException($"A ticket cannot go from {ticket.Status} to {next}.");

        ticket.Status = next;
        ticket.ResolvedAt = next == TicketStatus.Resolved ? Now() : null;
        await db.SaveChangesAsync();
        return ticket;
    }

    public async Task<Comment?> AddCommentAsync(int ticketId, string text)
    {
        if (!await db.Tickets.AnyAsync(t => t.Id == ticketId)) return null;

        var comment = new Comment { TicketId = ticketId, Text = text.Trim(), CreatedAt = Now() };
        db.Comments.Add(comment);
        await db.SaveChangesAsync();
        return comment;
    }

    public async Task<TicketStats> GetStatsAsync()
    {
        var counts = await db.Tickets
            .GroupBy(t => t.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count);

        var resolved = await db.Tickets
            .Where(t => t.ResolvedAt != null)
            .Select(t => new { t.CreatedAt, ResolvedAt = t.ResolvedAt!.Value })
            .ToListAsync();

        double? average = resolved.Count == 0
            ? null
            : Math.Round(resolved.Average(t => (t.ResolvedAt - t.CreatedAt).TotalHours), 1);

        return new TicketStats(
            counts.GetValueOrDefault(TicketStatus.Open),
            counts.GetValueOrDefault(TicketStatus.InProgress),
            counts.GetValueOrDefault(TicketStatus.Resolved),
            average);
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
