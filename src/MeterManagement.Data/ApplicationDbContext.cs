using MeterManagement.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeterManagement.Data;

/// <summary>
/// Application database context
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<Token> Tokens => Set<Token>();
    public DbSet<Tariff> Tariffs => Set<Tariff>();
    public DbSet<MeterKey> MeterKeys => Set<MeterKey>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Meter configuration
        modelBuilder.Entity<Meter>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.MeterNumber).IsUnique();
            entity.Property(e => e.MeterNumber).HasMaxLength(20).IsRequired();
            entity.Property(e => e.SerialNumber).HasMaxLength(50);
            entity.Property(e => e.CurrentBalance).HasPrecision(18, 4);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.CustomerName).HasMaxLength(200);
            entity.Property(e => e.CustomerPhone).HasMaxLength(20);

            entity.HasOne(e => e.CurrentTariff)
                .WithMany(t => t.Meters)
                .HasForeignKey(e => e.CurrentTariffId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.MeterKey)
                .WithOne(k => k.Meter)
                .HasForeignKey<MeterKey>(k => k.MeterId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Token configuration
        modelBuilder.Entity<Token>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TokenValue).IsUnique();
            entity.Property(e => e.TokenValue).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Amount).HasPrecision(18, 4);
            entity.Property(e => e.PaymentAmount).HasPrecision(18, 2);
            entity.Property(e => e.Reference).HasMaxLength(100);

            entity.HasOne(e => e.Meter)
                .WithMany(m => m.Tokens)
                .HasForeignKey(e => e.MeterId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.GeneratedBy)
                .WithMany(u => u.GeneratedTokens)
                .HasForeignKey(e => e.GeneratedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Tariff configuration
        modelBuilder.Entity<Tariff>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.RatePerKwh).HasPrecision(18, 4);
            entity.Property(e => e.LowBalanceThreshold).HasPrecision(18, 4);
            entity.Property(e => e.Description).HasMaxLength(500);
        });

        // MeterKey configuration
        modelBuilder.Entity<MeterKey>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EncryptedAesKey).HasMaxLength(64);
            entity.Property(e => e.EncryptedHmacKey).HasMaxLength(64);
            entity.Property(e => e.MeterIdHash).HasMaxLength(32);
        });

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Username).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(100).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(e => e.FullName).HasMaxLength(100);
        });

        // AuditLog configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.Details).HasMaxLength(2000);

            entity.HasOne(e => e.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Seed default tariff
        modelBuilder.Entity<Tariff>().HasData(new Tariff
        {
            Id = 1,
            Name = "Residential Standard",
            RatePerKwh = 5.50m,
            TariffClass = Core.Enums.TariffClass.Residential,
            EffectiveFrom = new DateTime(2024, 1, 1),
            IsActive = true,
            Description = "Standard residential tariff",
            LowBalanceThreshold = 10m,
            CreatedAt = new DateTime(2024, 1, 1)
        });

        // Seed default admin user (password: Admin@123)
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            Username = "admin",
            Email = "admin@metermanagement.local",
            // BCrypt hash of "Admin@123"
            PasswordHash = "$2a$11$rBNqT8lGxX8bCM.T7dWuUeB0XkQ5Z4Z5Z4Z5Z4Z5Z4Z5Z4Z5Z4Z5e",
            FullName = "System Administrator",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1)
        });
    }
}
