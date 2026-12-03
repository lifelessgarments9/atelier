using Microsoft.EntityFrameworkCore;

namespace MyApi.Models;

public sealed class AtelierContext(DbContextOptions<AtelierContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.Property(u => u.IsTelegramVerified).IsConcurrencyToken();
            entity.HasIndex(u => u.Username).IsUnique().HasDatabaseName("ux_users_username");
            entity.HasIndex(u => u.TelegramUserId).IsUnique().HasDatabaseName("ux_users_telegramid");
        });

        builder.Entity<Service>().ToTable("services");

        builder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasOne(o => o.User).WithMany(u => u.Orders).HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(o => new { o.UserId, o.RequestId }).IsUnique().HasDatabaseName("ux_orders_request");
            entity.Property(o => o.TotalPrice).HasPrecision(12, 2);
            entity.Property(o => o.Status).IsConcurrencyToken();
            entity.Property(o => o.ServiceIds).HasColumnType("integer[]");
            entity.Property(o => o.ServiceNames).HasColumnType("text[]");
        });

        builder.Entity<PendingRegistration>(entity =>
        {
            entity.ToTable("registration_challenges");
            entity.HasIndex(p => p.ChallengeHash).IsUnique();
            entity.HasIndex(p => p.ExpiresAt);
            entity.Property(p => p.Version).IsConcurrencyToken();
        });

        foreach (var entity in builder.Model.GetEntityTypes())
        foreach (var property in entity.GetProperties())
            property.SetColumnName(property.Name.ToLowerInvariant());
    }
}
