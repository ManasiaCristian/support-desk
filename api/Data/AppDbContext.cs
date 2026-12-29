using Microsoft.EntityFrameworkCore;
using SupportDesk.Api.Models;

namespace SupportDesk.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Title).HasMaxLength(120);
            ticket.Property(t => t.CustomerEmail).HasMaxLength(254);

            // Store enums as readable text instead of numbers.
            ticket.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            ticket.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);

            // The list page filters by status, so that column gets an index.
            ticket.HasIndex(t => t.Status);

            // Deleting a ticket also deletes its comments.
            ticket.HasMany(t => t.Comments).WithOne()
                  .HasForeignKey(c => c.TicketId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
