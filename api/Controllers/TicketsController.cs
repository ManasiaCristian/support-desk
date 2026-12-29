using Microsoft.AspNetCore.Mvc;
using SupportDesk.Api.Models;
using SupportDesk.Api.Services;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public class TicketsController(TicketService tickets, TicketXmlExporter exporter) : ControllerBase
{
    [HttpGet]
    public Task<List<Ticket>> List(TicketStatus? status, TicketPriority? priority, string? search) =>
        tickets.ListAsync(status, priority, search);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Ticket>> Get(int id)
    {
        var ticket = await tickets.GetAsync(id);
        return ticket is null ? NotFound() : ticket;
    }

    [HttpPost]
    public async Task<ActionResult<Ticket>> Create(CreateTicketRequest request)
    {
        var ticket = await tickets.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket);
    }

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<Ticket>> ChangeStatus(int id, ChangeStatusRequest request)
    {
        try
        {
            var ticket = await tickets.ChangeStatusAsync(id, request.Status!.Value);
            return ticket is null ? NotFound() : ticket;
        }
        catch (InvalidOperationException error)
        {
            // 409: the request is valid, but not for the ticket's current status.
            return Conflict(new ProblemDetails { Title = error.Message, Status = 409 });
        }
    }

    [HttpPost("{id:int}/comments")]
    public async Task<ActionResult<Comment>> AddComment(int id, AddCommentRequest request)
    {
        var comment = await tickets.AddCommentAsync(id, request.Text);
        return comment is null ? NotFound() : Created($"/api/tickets/{id}", comment);
    }

    [HttpGet("stats")]
    public Task<TicketStats> Stats() => tickets.GetStatsAsync();

    [HttpGet("export.xml")]
    public async Task<ContentResult> ExportXml()
    {
        var document = exporter.Export(await tickets.ListAsync(null, null, null));
        return Content(document.ToString(), "application/xml");
    }
}
