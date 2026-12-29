using System.Xml.Linq;
using System.Xml.Schema;
using SupportDesk.Api.Models;

namespace SupportDesk.Api.Services;

/// <summary>Turns tickets into XML and checks the result against tickets.xsd.</summary>
public class TicketXmlExporter
{
    private readonly XmlSchemaSet _schemas = new();

    public TicketXmlExporter()
    {
        _schemas.Add("", Path.Combine(AppContext.BaseDirectory, "Schemas", "tickets.xsd"));
    }

    public XDocument Export(IEnumerable<Ticket> tickets)
    {
        var document = new XDocument(
            new XElement("tickets",
                tickets.Select(t => new XElement("ticket",
                    new XAttribute("id", t.Id),
                    new XElement("title", t.Title),
                    new XElement("customerEmail", t.CustomerEmail),
                    new XElement("priority", t.Priority),
                    new XElement("status", t.Status),
                    new XElement("createdAt", DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc))))));

        document.Validate(_schemas, (_, error) => throw error.Exception);
        return document;
    }
}
