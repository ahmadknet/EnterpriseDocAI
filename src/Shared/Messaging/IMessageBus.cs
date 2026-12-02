using EnterpriseDocAI.Shared.Events;

namespace EnterpriseDocAI.Shared.Messaging;

public interface IMessagePublisher
{
    Task PublishDocumentUploadedAsync(DocumentUploadedEvent evt, CancellationToken cancellationToken = default);
}

public interface IMessageConsumer
{
    Task<DocumentUploadedEvent?> TryDequeueAsync(CancellationToken cancellationToken = default);
}
