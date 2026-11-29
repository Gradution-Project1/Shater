using Module.User.Domain.Enums;

namespace Module.User.Domain.Models;

public class AccountDeletionRequest
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime ScheduledPurgeAt { get; set; }
    public AccountDeletionStatus Status { get; set; } = AccountDeletionStatus.Pending;
    public DateTime? CancelledAt { get; set; }
}