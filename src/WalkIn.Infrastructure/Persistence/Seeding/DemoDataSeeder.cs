using Microsoft.EntityFrameworkCore;
using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.ValueObjects;

namespace WalkIn.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo drives so the API returns something before real sources exist (Phase 2+).
/// Dates are relative to the day the database is first seeded, so "today" has
/// results. Drop the database to re-seed around a new date.
/// Companies are Microsoft's fictional sample names; no real employers.
/// </summary>
internal static class DemoDataSeeder
{
    public static async Task SeedAsync(WalkInDbContext db, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await db.WalkInDrives.AnyAsync(cancellationToken))
        {
            return;
        }

        db.WalkInDrives.AddRange(Create(today, now));
        await db.SaveChangesAsync(cancellationToken);
    }

    public static IReadOnlyList<WalkInDrive> Create(DateOnly today, DateTimeOffset now)
    {
        static Skill[] Skills(params string[] names) => [.. names.Select(n => new Skill(n))];
        static TimeWindow Hours(int start, int end) => new(new TimeOnly(start, 0), new TimeOnly(end, 0));
        var docs = new[] { "Updated resume (2 copies)", "Government photo ID", "Passport-size photo" };

        var drives = new List<WalkInDrive>
        {
            WalkInDrive.CreateDraft(
                ".NET Developer – Walk-in Drive", new Company("Contoso Technologies", "contoso.example"), ".NET Developer",
                Skills("C#", "ASP.NET Core", "SQL Server", "Azure"), new ExperienceRange(3, 6),
                new DateRange(today, today.AddDays(2)), Hours(10, 13),
                new Venue("Tidel Park, Ground Floor, Taramani", "Chennai"),
                new DriveSource(SourceType.Manual), new Contact("Priya (HR)", Email: "careers@contoso.example"), docs, trustScore: 80),

            WalkInDrive.CreateDraft(
                "Azure .NET Developer – Hiring Day", new Company("Fabrikam Software"), "Azure Developer",
                Skills(".NET 8", "Azure Functions", "AKS", "Service Bus"), new ExperienceRange(2, 5),
                DateRange.SingleDay(today), Hours(11, 15),
                new Venue("Olympia Tech Park, Guindy", "Chennai"),
                new DriveSource(SourceType.JobAlertEmail), documentsToBring: docs, trustScore: 60),

            WalkInDrive.CreateDraft(
                "Senior Developer – .NET Core & Angular", new Company("Northwind Traders"), "Full Stack Developer",
                Skills("C#", ".NET Core", "Angular", "Entity Framework"), new ExperienceRange(5, 9),
                new DateRange(today.AddDays(-1), today.AddDays(1)), Hours(9, 12),
                new Venue("Manyata Tech Park, Hebbal", "Bengaluru"),
                new DriveSource(SourceType.PastedText), trustScore: 50),

            WalkInDrive.CreateDraft(
                "Java Backend Developer Walk-in", new Company("Tailspin Toys"), "Java Developer",
                Skills("Java", "Spring Boot", "Kafka"), new ExperienceRange(2, 6),
                DateRange.SingleDay(today), Hours(10, 16),
                new Venue("HITEC City, Madhapur", "Hyderabad"),
                new DriveSource(SourceType.JobAlertEmail), trustScore: 70),

            WalkInDrive.CreateDraft(
                ".NET Developer (Blazor) – Weekend Drive", new Company("Adventure Works"), ".NET Developer",
                Skills("C#", "Blazor", "Azure SQL"), new ExperienceRange(1, 4),
                new DateRange(today.AddDays(3), today.AddDays(4)), Hours(10, 14),
                new Venue("SIPCOT IT Park, Siruseri", "Chennai"),
                new DriveSource(SourceType.Telegram), trustScore: 40),

            WalkInDrive.CreateDraft(
                "Azure .NET Developer – Walk-in", new Company("Woodgrove Bank"), "Azure .NET Developer",
                Skills("C#", "Azure App Service", "Key Vault"), new ExperienceRange(4),
                new DateRange(today.AddDays(-5), today.AddDays(-2)), Hours(10, 13),
                new Venue("DLF Cybercity, Manapakkam", "Chennai"),
                new DriveSource(SourceType.CareerPage), trustScore: 90),
        };

        foreach (var drive in drives)
        {
            drive.Publish(now);
        }

        // One draft (not reviewed yet) and one flagged drive: both match ".NET" but must not be listed.
        var draft = WalkInDrive.CreateDraft(
            ".NET Developer – unverified post", new Company("Unknown Consultancy"), ".NET Developer",
            Skills("C#"), ExperienceRange.Any, DateRange.SingleDay(today), Hours(10, 12),
            new Venue("Anna Salai", "Chennai"), new DriveSource(SourceType.Community));
        drives.Add(draft);

        var flagged = WalkInDrive.CreateDraft(
            ".NET Developer – Pay to Register", new Company("Quick Jobs Placement"), ".NET Developer",
            Skills("C#", ".NET"), ExperienceRange.Any, DateRange.SingleDay(today), Hours(9, 18),
            new Venue("T. Nagar", "Chennai"), new DriveSource(SourceType.Community));
        flagged.Publish(now);
        flagged.Flag("Asks candidates for a registration fee.", now);
        drives.Add(flagged);

        foreach (var drive in drives)
        {
            drive.ClearDomainEvents();
        }

        return drives;
    }
}
