using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SupportDesk.Api.Data;
using SupportDesk.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<TicketService>();
builder.Services.AddSingleton<TicketXmlExporter>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

// Creates the database file and its tables on the first run.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.MapControllers();
app.Run();

// Lets the test project start this app.
public partial class Program;
