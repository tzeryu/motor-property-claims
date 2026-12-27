using Claims.Domain.Entities;
using Claims.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Claims.Infrastructure.Persistence.Configurations;
public sealed class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents"); builder.HasKey(i => i.Id);
        builder.Property(i => i.IncidentNumber).IsRequired().HasMaxLength(30);
        builder.HasIndex(i => i.IncidentNumber).IsUnique();
        builder.Property(i => i.ReportedByUserId).IsRequired();
        builder.Property(i => i.IncidentDate).HasColumnType("date").IsRequired();
        builder.Property(i => i.Location).IsRequired().HasMaxLength(300);
        builder.Property(i => i.Description).IsRequired().HasMaxLength(2000);
        builder.Property(i => i.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.ReportedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(i => i.Claims).WithOne().HasForeignKey(c => c.IncidentId).OnDelete(DeleteBehavior.SetNull);
        builder.Navigation(i => i.Claims).HasField("_claims").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
