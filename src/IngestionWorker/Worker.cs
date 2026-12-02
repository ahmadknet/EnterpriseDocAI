using EnterpriseDocAI.Shared.Messaging;
using EnterpriseDocAI.Shared.Models;
using EnterpriseDocAI.Shared.Services;
using EnterpriseDocAI.Shared.Storage;
using Microsoft.SemanticKernel.Embeddings;

#pragma warning disable SKEXP0001

namespace EnterpriseDocAI.IngestionWorker;

public sealed class DocumentIngestionBackgroundService : BackgroundService
{
    private readonly IMessageConsumer _consumer;
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly IVectorStoreRepository _vectorStore;
    private readonly ILogger<DocumentIngestionBackgroundService> _logger;

    public DocumentIngestionBackgroundService(
        IMessageConsumer consumer,
        ITextEmbeddingGenerationService embeddingService,
        IVectorStoreRepository vectorStore,
        ILogger<DocumentIngestionBackgroundService> logger)
    {
        _consumer = consumer;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DocumentIngestionBackgroundService started and polling queue...");

        while (!stoppingToken.IsCancellationRequested)
        {
            var evt = await _consumer.TryDequeueAsync(stoppingToken);
            if (evt is null)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                continue;
            }

            try
            {
                _logger.LogInformation("Ingesting document {DocumentId} ({FileName})", evt.DocumentId, evt.FileName);

                var textChunks = TextChunker.ChunkText(evt.RawText);
                if (textChunks.Count == 0)
                    continue;

                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(
                    textChunks.ToList(),
                    cancellationToken: stoppingToken);

                var records = textChunks.Select((content, idx) => new DocumentChunk(
                    ChunkId: $"{evt.DocumentId}:{idx}",
                    DocumentId: evt.DocumentId,
                    FileName: evt.FileName,
                    TenantId: evt.TenantId,
                    ChunkIndex: idx,
                    Content: content,
                    Embedding: embeddings[idx].ToArray()));

                await _vectorStore.UpsertChunksAsync(records, stoppingToken);
                _logger.LogInformation("Indexed {Count} chunks for {FileName}", textChunks.Count, evt.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ingest document {DocumentId}", evt.DocumentId);
            }
        }
    }
}
