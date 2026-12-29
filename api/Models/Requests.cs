using System.ComponentModel.DataAnnotations;

namespace SupportDesk.Api.Models;

// What the client is allowed to send. Keeping these apart from the database
// entities means a caller can never set fields such as Id or CreatedAt.
// [ApiController] checks these rules and answers 400 when one is broken.

public class CreateTicketRequest
{
    [Required, StringLength(120, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required, StringLength(2000)]
    public string Description { get; set; } = "";

    [Required, EmailAddress]
    public string CustomerEmail { get; set; } = "";

    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
}

public class ChangeStatusRequest
{
    [Required]
    public TicketStatus? Status { get; set; }
}

public class AddCommentRequest
{
    [Required, StringLength(1000)]
    public string Text { get; set; } = "";
}

public record TicketStats(int Open, int InProgress, int Resolved, double? AverageHoursToResolve);
