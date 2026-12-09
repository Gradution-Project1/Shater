-- Reference data for the parental consent screen (S1-03).
-- Not part of EF migrations: run it once per database (local, hosted, or CI).
-- Idempotent: re-running updates the same row and keeps a single active version.
SET NOCOUNT ON;

DECLARE @Id      uniqueidentifier = '11111111-1111-1111-1111-111111111111';
DECLARE @Version nvarchar(50)     = N'v1';
DECLARE @Title   nvarchar(200)    = N'Parental Consent';
DECLARE @Description nvarchar(1000) = N'Before you create a child profile, please review how we collect, use and protect your child''s data.';

DECLARE @Content nvarchar(max) = N'[
  {"Heading":"What we collect","Text":"Your email address and your child''s first name, birthdate and learning progress. We never collect your child''s email, phone number or location, and your child never logs in directly."},
  {"Heading":"How we use it","Text":"We use this data only to personalise lessons, show you your child''s progress and keep the account secure. We do not sell it and we do not use it for advertising."},
  {"Heading":"How we protect it","Text":"Data is encrypted in transit and at rest. Access is limited to the people who need it to run the service."},
  {"Heading":"Your choices","Text":"You can edit your child''s profile at any time and you can delete the account, which starts a 30-day grace period before the data is anonymised."},
  {"Heading":"Your consent","Text":"By approving, you confirm that you are the parent or legal guardian and that you consent to this processing under COPPA and GDPR-K."}
]';

-- Keep exactly one active version so GetActiveContentAsync is deterministic.
UPDATE [user].[ApprovalContents]
SET IsActive = 0
WHERE Id <> @Id;

IF EXISTS (SELECT 1 FROM [user].[ApprovalContents] WHERE Id = @Id)
BEGIN
    UPDATE [user].[ApprovalContents]
    SET Title       = @Title,
        Description = @Description,
        Version     = @Version,
        IsActive    = 1,
        CreatedAt   = SYSUTCDATETIME(),
        Content     = @Content
    WHERE Id = @Id;
END
ELSE
BEGIN
    INSERT INTO [user].[ApprovalContents]
        (Id, Title, Description, Version, IsActive, CreatedAt, Content)
    VALUES
        (@Id, @Title, @Description, @Version, 1, SYSUTCDATETIME(), @Content);
END

SELECT Id, Title, Version, IsActive, CreatedAt, Content
FROM [user].[ApprovalContents];
