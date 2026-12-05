using Microsoft.EntityFrameworkCore;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Approvals.Seed;

public static class ApprovalContentSeeder
{
    public static readonly Guid Version1Id =
        new("6f0d7c47-6a4e-4a63-9d5a-1b2c3d4e5f60");

    public static async Task SeedAsync(
        UserDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var alreadySeeded = await dbContext.ApprovalContents
            .AnyAsync(x => x.Id == Version1Id, cancellationToken);

        if (alreadySeeded)
        {
            return;
        }

        await dbContext.ApprovalContents
            .Where(x => x.IsActive)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.IsActive, false),
                cancellationToken);

        dbContext.ApprovalContents.Add(new ApprovalContent
        {
            Id = Version1Id,
            Title = "Parental Consent Required",
            Description =
                "Please review the following information before giving your " +
                "consent to create a child profile.",
            Version = "1.0",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Sections =
            [
                new ApprovalSection
                {
                    Heading = "Information We Collect",
                    Text =
                        "We collect your child's nickname, age information, " +
                        "learning progress, and saved coding projects."
                },
                new ApprovalSection
                {
                    Heading = "How We Use It",
                    Text =
                        "We use this information to personalize coding lessons, " +
                        "provide AI-powered learning hints, save learning " +
                        "progress, and generate progress insights for parents."
                },
                new ApprovalSection
                {
                    Heading = "Parent Control",
                    Text =
                        "You can request access to, correction of, or deletion " +
                        "of your child's personal data, and withdraw your " +
                        "consent through Parent Settings or by contacting us."
                },
                new ApprovalSection
                {
                    Heading = "Parental Agreement",
                    Text =
                        "I confirm that I am the child's parent or legal " +
                        "guardian and have the authority to provide consent. " +
                        "I have read the Children's Privacy Policy and agree " +
                        "to the collection and use of my child's personal " +
                        "data as described in it."
                }
            ]
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
