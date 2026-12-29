# Support Desk

A small ticket tracker for a support team. An agent creates tickets, moves them from open to resolved and sees how long they take.

**Built with:** C#, ASP.NET Core Web API, Entity Framework Core, SQLite, React, TypeScript, xUnit

## What it does

- Create, list, search and filter tickets, and add comments.
- Follow a fixed path: Open → In progress → Resolved. A resolved ticket can be reopened.
- Count tickets per status and show the average time to resolve one.
- Export all tickets as XML that is checked against an XSD schema.

## Run it

You need the .NET 11 SDK and Node.js 24.

```
cd api
dotnet run
```

In a second terminal:

```
cd web
npm install
npm run dev
```

Open http://localhost:5173. The database file is created on the first run.

Run the tests from the main folder with `dotnet test`.

## How it is built

| Part | Job |
| --- | --- |
| `api/Controllers/TicketsController.cs` | Reads the HTTP request and picks the status code. No rules here. |
| `api/Services/TicketService.cs` | All ticket rules and database queries. |
| `api/Services/TicketXmlExporter.cs` | Builds the XML and validates it. |
| `api/Data/AppDbContext.cs` | The tables, one index and the ticket-to-comments link. |
| `web/src/api.ts` | Every call from the page to the API. |
| `web/src/App.tsx` | Loads the data and holds the page state. |

## Choices worth explaining

- **Request classes are separate from database classes.** A caller cannot set `Id` or `CreatedAt`, because those fields are not in the request.
- **409 Conflict for a forbidden status change.** The request is well formed, but it does not fit the ticket's current status.
- **The clock is passed in.** Tests can move time forward instead of waiting, so the average time to resolve can be checked exactly.
- **Two kinds of tests.** `TicketServiceTests` checks the rules. `TicketsApiTests` starts the whole app and calls it over HTTP.

## Ideas for later

- Sign-in for agents
- Pages for long lists
- Database migrations instead of `EnsureCreated`
