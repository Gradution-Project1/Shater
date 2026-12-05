using Microsoft.AspNetCore.Identity;
using Module.User.Domain.Enums;

namespace Module.User.Domain.Models;

public class User : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Parent;
    public AccountStatus Status { get; set; } = AccountStatus.pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ChildProfile> Children { get; set; } = new List<ChildProfile>();
    public ICollection<ParentalConsent> Consents { get; set; } = new List<ParentalConsent>();
    public ICollection<ParentApproval> Approvals { get; set; } = new List<ParentApproval>();
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
    public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    public ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; } = new List<EmailVerificationToken>();
    public ICollection<AccountDeletionRequest> AccountDeletionRequests { get; set; } = new List<AccountDeletionRequest>();
}