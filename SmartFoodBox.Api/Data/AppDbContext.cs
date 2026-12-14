using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Entities;

namespace SmartFoodBox.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<FoodBox> FoodBoxes => Set<FoodBox>();
    public DbSet<Sensor> Sensors => Set<Sensor>();
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<FoodCategory> FoodCategories => Set<FoodCategory>();
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();
    public DbSet<AlertRule> AlertRules => Set<AlertRule>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ConsumptionHistory> ConsumptionHistories => Set<ConsumptionHistory>();
    public DbSet<FoodWasteLog> FoodWasteLogs => Set<FoodWasteLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.UserName).IsUnique();
        });

        modelBuilder.Entity<FoodBox>(e =>
        {
            e.HasIndex(b => b.DeviceCode).IsUnique();
        });

        modelBuilder.Entity<SensorReading>(e =>
        {
            e.HasIndex(r => new { r.SensorId, r.RecordedAt });
        });

        // A rule bound to a removed sensor is meaningless, so it goes with the sensor.
        modelBuilder.Entity<AlertRule>()
            .HasOne(r => r.Sensor)
            .WithMany()
            .HasForeignKey(r => r.SensorId)
            .OnDelete(DeleteBehavior.Cascade);

        // Alerts and notifications are history: keep them when their rule, sensor or alert is removed.
        modelBuilder.Entity<Alert>(e =>
        {
            e.HasOne(a => a.AlertRule)
                .WithMany()
                .HasForeignKey(a => a.AlertRuleId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(a => a.Sensor)
                .WithMany()
                .HasForeignKey(a => a.SensorId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.Alert)
            .WithMany()
            .HasForeignKey(n => n.AlertId)
            .OnDelete(DeleteBehavior.SetNull);

        // Reference data: food storage profiles defined by the bioengineering team.
        // Users, boxes and sensors are not seeded; boxes are registered via POST /api/boxes.
        modelBuilder.Entity<FoodCategory>().HasData(
            new FoodCategory
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555551"),
                Name = "Dairy Products",
                Description = "Target: Pseudomonas fluorescens (Cold-active LipA lipase)",
                IsActive = true,
                MinSafeTemp = 1.0,
                MaxSafeTemp = 4.0,
                TempAlarmTrigger = 4.5,
                MinSafeRh = 80.0,
                MaxSafeRh = 85.0,
                LowRhAlarmTrigger = null,
                HighRhAlarmTrigger = 88.0,
                DefaultShelfLifeDays = 7,
                SpoilageBufferHours = 8,
                HourlyLossMultiplier = 3.0
            },
            new FoodCategory
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555552"),
                Name = "Meat, Poultry & Fish",
                Description = "Target: Pseudomonas fluorescens (AprX protease / LipA lipase)",
                IsActive = true,
                MinSafeTemp = 0.0,
                MaxSafeTemp = 2.0,
                TempAlarmTrigger = 4.0,
                MinSafeRh = 85.0,
                MaxSafeRh = 90.0,
                LowRhAlarmTrigger = null,
                HighRhAlarmTrigger = 92.0,
                DefaultShelfLifeDays = 4,
                SpoilageBufferHours = 6,
                HourlyLossMultiplier = 3.5
            },
            new FoodCategory
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555553"),
                Name = "Fresh Fruits & Vegetables",
                Description = "Target: Pectobacterium carotovorum / Botrytis",
                IsActive = true,
                MinSafeTemp = 2.0,
                MaxSafeTemp = 6.0,
                TempAlarmTrigger = 7.0,
                MinSafeRh = 85.0,
                MaxSafeRh = 95.0,
                LowRhAlarmTrigger = 83.0,
                HighRhAlarmTrigger = 95.0,
                DefaultShelfLifeDays = 7,
                SpoilageBufferHours = 12,
                HourlyLossMultiplier = 2.5
            },
            new FoodCategory
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555554"),
                Name = "Grains, Rice & Seeds (Dry)",
                Description = "Target: Aspergillus flavus / Penicillium (Spore germination)",
                IsActive = true,
                MinSafeTemp = 0.0,
                MaxSafeTemp = 15.0,
                TempAlarmTrigger = 20.0,
                MinSafeRh = 50.0,
                MaxSafeRh = 65.0,
                LowRhAlarmTrigger = null,
                HighRhAlarmTrigger = 65.0,
                DefaultShelfLifeDays = 180,
                SpoilageBufferHours = 48,
                HourlyLossMultiplier = 2.0
            },
            new FoodCategory
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                Name = "Cooked Leftovers",
                Description = "Target: Bacillus cereus / Staphylococcus aureus",
                IsActive = true,
                MinSafeTemp = 0.0,
                MaxSafeTemp = 4.0,
                TempAlarmTrigger = 5.0,
                MinSafeRh = 80.0,
                MaxSafeRh = 90.0,
                LowRhAlarmTrigger = null,
                HighRhAlarmTrigger = 92.0,
                DefaultShelfLifeDays = 3,
                SpoilageBufferHours = 4,
                HourlyLossMultiplier = 3.5
            }
        );
    }
}