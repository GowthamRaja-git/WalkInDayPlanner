using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalkIn.Domain.WalkIns;
using WalkIn.Domain.WalkIns.ValueObjects;

namespace WalkIn.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the WalkInDrive aggregate to one table.
///
/// Value objects are mapped as EF Core *complex types*: their values are stored
/// as columns in the owner's table (FromDate, ToDate, …), with no key or table
/// of their own, which matches value-object semantics.
/// Skills are a list of value objects, stored as a JSON column.
/// </summary>
internal sealed class WalkInDriveConfiguration : IEntityTypeConfiguration<WalkInDrive>
{
    public void Configure(EntityTypeBuilder<WalkInDrive> builder)
    {
        builder.ToTable("WalkInDrives");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id)
            .HasConversion(id => id.Value, value => new WalkInDriveId(value))
            .ValueGeneratedNever();

        builder.Property(d => d.Title).HasMaxLength(WalkInDrive.TitleMaxLength);
        builder.Property(d => d.Role).HasMaxLength(WalkInDrive.RoleMaxLength);
        builder.Property(d => d.Salary).HasMaxLength(100);
        builder.Property(d => d.FlagReason).HasMaxLength(500);
        builder.Property(d => d.SearchText).HasMaxLength(2000);

        // Store enums as text: readable in the database, and safe if enum members are reordered.
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);

        // Domain events are in-memory only.
        builder.Ignore(d => d.DomainEvents);

        builder.ComplexProperty(d => d.Company, company =>
        {
            company.Property(c => c.Name).HasColumnName("CompanyName").HasMaxLength(200);
            company.Property(c => c.Website).HasColumnName("CompanyWebsite").HasMaxLength(300);
        });

        builder.ComplexProperty(d => d.Experience, experience =>
        {
            experience.Property(e => e.MinYears).HasColumnName("ExperienceMinYears");
            experience.Property(e => e.MaxYears).HasColumnName("ExperienceMaxYears");
        });

        builder.ComplexProperty(d => d.Dates, dates =>
        {
            dates.Property(r => r.From).HasColumnName("FromDate");
            dates.Property(r => r.To).HasColumnName("ToDate");
        });

        builder.ComplexProperty(d => d.Hours, hours =>
        {
            hours.Property(w => w.Start).HasColumnName("StartTime");
            hours.Property(w => w.End).HasColumnName("EndTime");
        });

        builder.ComplexProperty(d => d.Venue, venue =>
        {
            venue.Property(v => v.Address).HasColumnName("VenueAddress").HasMaxLength(500);
            venue.Property(v => v.City).HasColumnName("VenueCity").HasMaxLength(100);

            // Optional (nullable) nested complex type: null until geocoded.
            venue.ComplexProperty(v => v.Location, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("VenueLatitude");
                location.Property(l => l.Longitude).HasColumnName("VenueLongitude");
            });
        });

        builder.ComplexProperty(d => d.Contact, contact =>
        {
            contact.Property(c => c.Name).HasColumnName("ContactName").HasMaxLength(150);
            contact.Property(c => c.Phone).HasColumnName("ContactPhone").HasMaxLength(30);
            contact.Property(c => c.Email).HasColumnName("ContactEmail").HasMaxLength(254);
        });

        builder.ComplexProperty(d => d.Source, source =>
        {
            source.Property(s => s.Type).HasColumnName("SourceType").HasConversion<string>().HasMaxLength(30);
            source.Property(s => s.Url).HasColumnName("SourceUrl").HasMaxLength(1000);
        });

        // A complex collection must be an IList<T>, but the domain exposes a read-only list
        // so callers can't add skills behind the aggregate's back. Map the private field instead.
        builder.Ignore(d => d.Skills);
        builder.ComplexCollection<List<Skill>, Skill>("_skills", skills =>
        {
            skills.ToJson("Skills");
            // Get-only properties aren't mapped by convention inside JSON; map Name explicitly.
            skills.Property(s => s.Name);
        });

        // A list of strings is a "primitive collection", also stored as JSON.
        builder.PrimitiveCollection(d => d.DocumentsToBring);
    }
}
