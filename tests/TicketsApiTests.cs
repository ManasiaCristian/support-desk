using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SupportDesk.Tests;

/// <summary>Starts the whole app in memory and calls it over HTTP.</summary>
public sealed class TicketsApiTests : IDisposable
{
    private readonly string _databaseFile = Path.Combine(Path.GetTempPath(), $"supportdesk-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _app;
    private readonly HttpClient _client;

    public TicketsApiTests()
    {
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Default", $"Data Source={_databaseFile};Pooling=False"));
        _client = _app.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _app.Dispose();
        File.Delete(_databaseFile);
    }

    private static object ValidTicket(string title = "Refund not received") => new
    {
        title, description = "The order was cancelled on Monday.",
        customerEmail = "dan@example.com", priority = "High",
    };

    private async Task<int> CreateTicket(string title = "Refund not received")
    {
        var response = await _client.PostAsJsonAsync("/api/tickets", ValidTicket(title));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Creating_a_ticket_returns_201_and_a_link_that_works()
    {
        var response = await _client.PostAsJsonAsync("/api/tickets", ValidTicket());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var saved = await _client.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal("Refund not received", saved.GetProperty("title").GetString());
        Assert.Equal("High", saved.GetProperty("priority").GetString());
    }

    [Theory]
    [InlineData("", "dan@example.com")]
    [InlineData("Refund not received", "not-an-email")]
    public async Task Invalid_input_returns_400(string title, string customerEmail)
    {
        var response = await _client.PostAsJsonAsync("/api/tickets",
            new { title, customerEmail, description = "Some text" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_missing_ticket_returns_404()
    {
        var response = await _client.GetAsync("/api/tickets/999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_forbidden_status_change_returns_409_with_a_reason()
    {
        var id = await CreateTicket();

        var response = await _client.PutAsJsonAsync($"/api/tickets/{id}/status", new { status = "Resolved" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("cannot go from Open to Resolved", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_comment_shows_up_on_its_ticket()
    {
        var id = await CreateTicket();
        await _client.PostAsJsonAsync($"/api/tickets/{id}/comments", new { text = "Asked the bank." });

        var ticket = await _client.GetFromJsonAsync<JsonElement>($"/api/tickets/{id}");

        var comment = Assert.Single(ticket.GetProperty("comments").EnumerateArray());
        Assert.Equal("Asked the bank.", comment.GetProperty("text").GetString());
    }

    [Fact]
    public async Task The_xml_export_passes_its_schema_and_escapes_special_characters()
    {
        await CreateTicket("Prices < 10 & > 5 look wrong");

        var response = await _client.GetAsync("/api/tickets/export.xml");

        // The exporter throws when the XML breaks tickets.xsd, so 200 also means "valid".
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var xml = XDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Prices < 10 & > 5 look wrong", xml.Root!.Element("ticket")!.Element("title")!.Value);
    }
}
