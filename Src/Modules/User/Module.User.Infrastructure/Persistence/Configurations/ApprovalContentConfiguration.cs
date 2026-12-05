using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.User.Domain.Models;

namespace Module.User.Infrastructure.Persistence.Configurations;

public class ApprovalContentConfiguration : IEntityTypeConfiguration<ApprovalContent>
{
    public void Configure(EntityTypeBuilder<ApprovalContent> builder)
    {
        builder.ToTable("ApprovalContents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Version).HasMaxLength(50).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.OwnsMany(x => x.Sections, sections =>
        {
            sections.ToJson("Content");

            sections.Property(x => x.Heading).HasMaxLength(200).IsRequired();
            sections.Property(x => x.Text).HasMaxLength(4000).IsRequired();
        });

        builder.HasIndex(x => new { x.Version, x.IsActive });
    }
}
