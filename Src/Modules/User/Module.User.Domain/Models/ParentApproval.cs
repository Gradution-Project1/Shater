using Module.User.Domain.Enums;

namespace Module.User.Domain.Models;

public class ParentApproval
{
    public Guid Id { get; set; }

    public Guid ParentId { get; set; }
    public User Parent { get; set; } = null!;

    public Guid ContentId { get; set; }
    public ApprovalContent Content { get; set; } = null!;

    public string ContentVersion { get; set; } = string.Empty;

    public ApprovalDecision Decision { get; set; }

    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;

    public string? IpAddress { get; set; }
}
