using CampaignTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CampaignTracker.Api.Data;

public class CampaignDbContext(DbContextOptions<CampaignDbContext> options) : DbContext(options)
{
    public const int NameMaxLength = 200;
    public const int EventTypeMaxLength = 50;

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Event> Events => Set<Event>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All dates are stored as UTC. datetime2 has no offset, so mark values read back as UTC
        // to make the JSON output carry a 'Z' suffix.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Campaign>(campaign =>
        {
            campaign.ToTable("Campaigns", t =>
                t.HasCheckConstraint("CK_Campaigns_EndAfterStart", "[EndDate] > [StartDate]"));

            campaign.HasKey(c => c.Id);
            campaign.Property(c => c.Name).IsRequired().HasMaxLength(NameMaxLength);
            campaign.Property(c => c.StartDate).HasColumnType("datetime2");
            campaign.Property(c => c.EndDate).HasColumnType("datetime2");

            // 1-to-many: a Campaign owns many Events; deleting a Campaign removes its Events.
            campaign.HasMany(c => c.Events)
                    .WithOne(e => e.Campaign)
                    .HasForeignKey(e => e.CampaignId)
                    .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Event>(evt =>
        {
            evt.ToTable("Events");
            evt.HasKey(e => e.Id);
            evt.Property(e => e.EventType).IsRequired().HasMaxLength(EventTypeMaxLength);
            evt.Property(e => e.Timestamp).HasColumnType("datetime2");

            // Supports the GET-by-id query (filter on CampaignId, order by Timestamp).
            evt.HasIndex(e => new { e.CampaignId, e.Timestamp });
        });

        SeedDemoData(modelBuilder);
    }

    // One demo campaign so the Angular detail page has events to show out of the box.
    private static void SeedDemoData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Campaign>().HasData(new Campaign
        {
            Id = 1,
            Name = "Spring Launch 2026",
            StartDate = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2026, 3, 31, 23, 59, 59, DateTimeKind.Utc),
        });

        modelBuilder.Entity<Event>().HasData(
            new Event { Id = 1, CampaignId = 1, EventType = "Impression", Timestamp = new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc) },
            new Event { Id = 2, CampaignId = 1, EventType = "Click", Timestamp = new DateTime(2026, 3, 2, 9, 5, 0, DateTimeKind.Utc) },
            new Event { Id = 3, CampaignId = 1, EventType = "Conversion", Timestamp = new DateTime(2026, 3, 3, 14, 30, 0, DateTimeKind.Utc) });
    }
}
