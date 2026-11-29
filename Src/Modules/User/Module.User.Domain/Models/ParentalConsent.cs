namespace Module.User.Domain.Models;

public class ParentalConsent
{
    public Guid Id { get; set; }

    public Guid ParentId { get; set; }
    public User Parent { get; set; } = null!;

    public Guid ChildId { get; set; }
    public ChildProfile Child { get; set; } = null!;

    public string ConsentVersion { get; set; } = string.Empty;
    public DateTime ConsentTimestamp { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
}