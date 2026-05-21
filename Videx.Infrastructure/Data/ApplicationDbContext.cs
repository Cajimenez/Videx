using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Videx.Domain.Entities;

namespace Videx.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<StoreLocation> StoreLocations => Set<StoreLocation>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Video> Videos => Set<Video>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Business
        builder.Entity<Business>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Category).IsRequired().HasMaxLength(100);
            e.HasOne(x => x.Owner).WithOne(x => x.Business)
                .HasForeignKey<Business>(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // StoreLocation
        builder.Entity<StoreLocation>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Address).IsRequired().HasMaxLength(500);
            e.HasOne(x => x.Business).WithMany(x => x.StoreLocations)
                .HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Zone
        builder.Entity<Zone>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasOne(x => x.StoreLocation).WithMany(x => x.Zones)
                .HasForeignKey(x => x.StoreLocationId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Video
        builder.Entity<Video>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(300);
            e.Property(x => x.StoragePath).IsRequired().HasMaxLength(1000);
            e.HasOne(x => x.Business).WithMany(x => x.Videos)
                .HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.StoreLocation).WithMany(x => x.Videos)
                .HasForeignKey(x => x.StoreLocationId).OnDelete(DeleteBehavior.ClientSetNull);
            e.HasOne(x => x.Zone).WithMany(x => x.Videos)
                .HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.ClientSetNull);
            // Comments.VideoId is NOT a FK — suppress EF auto-detection from this collection
            e.Ignore(x => x.Comments);
            e.HasQueryFilter(x => !x.IsDeleted);

            // Indexes for time-based and zone-based queries
            e.HasIndex(x => x.RecordedAt)
             .HasDatabaseName("IX_Videos_RecordedAt");
            e.HasIndex(x => new { x.ZoneId, x.RecordedAt })
             .HasDatabaseName("IX_Videos_ZoneId_RecordedAt");
            e.HasIndex(x => new { x.BusinessId, x.RecordedAt })
             .HasDatabaseName("IX_Videos_BusinessId_RecordedAt");
        });

        // Subscription
        builder.Entity<Subscription>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.User).WithMany(x => x.Subscriptions)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Business).WithMany(x => x.Subscriptions)
                .HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Payment
        builder.Entity<Payment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.Subscription).WithMany(x => x.Payments)
                .HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Comment
        // VideoId is intentionally NOT a FK — it stores either a real Video UUID
        // or a synthetic segment UUID generated on the client. No FK constraint.
        builder.Entity<Comment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Content).IsRequired().HasMaxLength(1000);
            e.HasOne(x => x.User).WithMany(x => x.Comments)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.Video);   // no navigation — VideoId is a plain column
            e.Property(x => x.VideoId).IsRequired();
            e.HasIndex(x => x.VideoId).HasDatabaseName("IX_Comments_VideoId");
            e.HasQueryFilter(x => !x.IsDeleted);
        });
    }
}
