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

        // Initial seed data for development and verification
        var seedDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var boxId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var tempSensorId = Guid.Parse("33333333-3333-3333-3333-333333333331");
        var humSensorId = Guid.Parse("33333333-3333-3333-3333-333333333332");
        var ruleId = Guid.Parse("44444444-4444-4444-4444-444444444441");

        modelBuilder.Entity<User>().HasData(new User
        {
            Id = userId,
            FullName = "Suleyman Baran Okcuoglu",
            Email = "baran@smartfoodbox.local",
            UserName = "baran",
            PasswordHash = "demo_hash",
            CreatedAt = seedDate,
            UpdatedAt = seedDate
        });

        modelBuilder.Entity<FoodBox>().HasData(new FoodBox
        {
            Id = boxId,
            UserId = userId,
            Name = "Main Kitchen Box",
            DeviceCode = "box-01",
            SerialNumber = "SFB-2026-001",
            MacAddress = "AA:BB:CC:DD:EE:01",
            CreatedAt = seedDate
        });

        modelBuilder.Entity<Sensor>().HasData(
            new Sensor { Id = tempSensorId, BoxId = boxId, SensorType = "Temperature", SerialNumber = "TMP-01", Unit = "C", CreatedAt = seedDate },
            new Sensor { Id = humSensorId, BoxId = boxId, SensorType = "Humidity", SerialNumber = "HUM-01", Unit = "%", CreatedAt = seedDate }
        );

        modelBuilder.Entity<AlertRule>().HasData(new AlertRule
        {
            Id = ruleId,
            BoxId = boxId,
            SensorId = tempSensorId,
            RuleType = "TEMP_HIGH",
            ThresholdValue = 8.0,
            ComparisonOperator = ">",
            CreatedAt = seedDate
        });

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