using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.User.Domain.Models;

namespace Module.User.Infrastructure.Persistence.Configurations;

public class ParentApprovalConfiguration : IEntityTypeConfiguration<ParentApproval>
{
    public void Configure(EntityTypeBuilder<ParentApproval> builder)
    {
        builder.ToTable("ParentApprovals");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ContentVersion).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.DecidedAt).IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(45);

        builder.HasIndex(x => x.ParentId).IsUnique();

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Approvals)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Content)
            .WithMany()
            .HasForeignKey(x => x.ContentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
