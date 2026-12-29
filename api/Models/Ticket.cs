namespace SupportDesk.Api.Models;

public enum TicketPriority { Low, Normal, High }

public enum TicketStatus { Open, InProgress, Resolved }

public class Ticket
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string CustomerEmail { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // One ticket has many comments.
    public List<Comment> Comments { get; set; } = [];
}

public class Comment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public required string Text { get; set; }
    public DateTime CreatedAt { get; set; }
}
