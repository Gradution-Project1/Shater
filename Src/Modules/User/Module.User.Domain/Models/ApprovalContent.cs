namespace Module.User.Domain.Models;

public class ApprovalContent
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<ApprovalSection> Sections { get; set; } = [];

    public string Version { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
