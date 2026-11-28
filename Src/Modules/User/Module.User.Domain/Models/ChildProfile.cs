namespace Module.User.Domain.Models;

public class ChildProfile
{
    public Guid Id { get; set; }

    public Guid ParentId { get; set; }
    public User Parent { get; set; } = null!;

    public string Nickname { get; set; } = string.Empty;

    public DateOnly? DobYearMonth { get; set; }

    public ParentalConsent? Consent { get; set; }
}