using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Module.User.Domain.Models;

namespace Module.User.Infrastructure.Persistence.Configurations;

public class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ResetSessionTokenHash).HasMaxLength(128);
        builder.Property(x => x.IpAddress).HasMaxLength(45);

        builder.HasIndex(x => new { x.UserId, x.UsedAt });
        builder.HasIndex(x => x.ResetSessionTokenHash)
            .IsUnique()
            .HasFilter("[ResetSessionTokenHash] IS NOT NULL");

        builder.HasOne(x => x.User)
            .WithMany(x => x.PasswordResetTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}