using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.User.Domain.Models;

namespace Module.User.Infrastructure.Persistence.Configurations;

public class ParentalConsentConfiguration : IEntityTypeConfiguration<ParentalConsent>
{
    public void Configure(EntityTypeBuilder<ParentalConsent> builder)
    {
        builder.ToTable("ParentalConsents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConsentVersion).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ConsentTimestamp).IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(45);

        builder.HasIndex(x => x.ChildId).IsUnique();

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Consents)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Child)
            .WithOne(x => x.Consent)
            .HasForeignKey<ParentalConsent>(x => x.ChildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}