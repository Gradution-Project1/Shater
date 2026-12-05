using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Module.User.Domain.Models;
using UserEntity = Module.User.Domain.Models.User;

namespace Module.User.Infrastructure.Persistence;

public class UserDbContext : IdentityDbContext<UserEntity, IdentityRole<Guid>, Guid>
{
    public UserDbContext(DbContextOptions<UserDbContext> options)
        : base(options)
    {
    }

    public DbSet<ChildProfile> ChildProfiles => Set<ChildProfile>();
    public DbSet<ParentalConsent> ParentalConsents => Set<ParentalConsent>();
    public DbSet<ApprovalContent> ApprovalContents => Set<ApprovalContent>();
    public DbSet<ParentApproval> ParentApprovals => Set<ParentApproval>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<AccountDeletionRequest> AccountDeletionRequests => Set<AccountDeletionRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("user");

        // Keep Identity table names aligned with the module schema.
        builder.Entity<UserEntity>().ToTable("Users");
        builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        builder.ApplyConfigurationsFromAssembly(typeof(UserDbContext).Assembly);
    }
}