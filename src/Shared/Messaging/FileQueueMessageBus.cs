using System.Text.Json;
using EnterpriseDocAI.Shared.Events;

namespace EnterpriseDocAI.Shared.Messaging;

/// <summary>
/// File-backed message queue simulating Azure Service Bus for local runs without external infrastructure.
/// Swap with Azure.Messaging.ServiceBus ServiceBusClient in production.
/// </summary>
public sealed class FileQueueMessageBus : IMessagePublisher, IMessageConsumer
{
    private readonly string _queueFilePath;
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public FileQueueMessageBus(string queueFilePath)
    {
        _queueFilePath = queueFilePath;
        var dir = Path.GetDirectoryName(_queueFilePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);
    }

    public async Task PublishDocumentUploadedAsync(DocumentUploadedEvent evt, CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            var line = JsonSerializer.Serialize(evt) + Environment.NewLine;
            await File.AppendAllTextAsync(_queueFilePath, line, cancellationToken);
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task<DocumentUploadedEvent?> TryDequeueAsync(CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_queueFilePath))
                return null;

            var lines = (await File.ReadAllLinesAsync(_queueFilePath, cancellationToken))
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            if (lines.Count == 0)
                return null;

            var first = lines[0];
            await File.WriteAllLinesAsync(_queueFilePath, lines.Skip(1), cancellationToken);
            return JsonSerializer.Deserialize<DocumentUploadedEvent>(first);
        }
        finally
        {
            Gate.Release();
        }
    }
}
