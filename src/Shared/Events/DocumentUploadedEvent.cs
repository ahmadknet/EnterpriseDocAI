namespace EnterpriseDocAI.Shared.Events;

public sealed record DocumentUploadedEvent(
    Guid DocumentId,
    string FileName,
    string TenantId,
    string RawText,
    DateTimeOffset OccurredAt);
