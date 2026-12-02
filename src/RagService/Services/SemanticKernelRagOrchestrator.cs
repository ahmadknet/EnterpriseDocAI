using System.Text;
using EnterpriseDocAI.Shared.Models;
using EnterpriseDocAI.Shared.Storage;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;

#pragma warning disable SKEXP0001

namespace EnterpriseDocAI.RagService.Services;

public sealed class SemanticKernelRagOrchestrator : IRagOrchestrator
{
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly IChatCompletionService _chatService;
    private readonly IVectorStoreRepository _vectorStore;
    private readonly ILogger<SemanticKernelRagOrchestrator> _logger;

    public SemanticKernelRagOrchestrator(
        ITextEmbeddingGenerationService embeddingService,
        IChatCompletionService chatService,
        IVectorStoreRepository vectorStore,
        ILogger<SemanticKernelRagOrchestrator> logger)
    {
        _embeddingService = embeddingService;
        _chatService = chatService;
        _vectorStore = vectorStore;
        _logger = logger;
    }

    public async Task<RagQueryResponse> AskAsync(RagQueryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            throw new ArgumentException("Question cannot be empty.", nameof(request));

        _logger.LogInformation("Processing RAG query for tenant {TenantId}", request.TenantId);

        // 1. Embed query using Semantic Kernel
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(
            request.Question,
            cancellationToken: cancellationToken);

        // 2. Retrieve top-k relevant chunks filtered by tenant
        var matches = await _vectorStore.SearchAsync(
            queryEmbedding.ToArray(),
            request.TenantId,
            request.TopK,
            cancellationToken);

        if (matches.Count == 0)
        {
            return new RagQueryResponse(
                "No indexed documents were found for this tenant. Upload a document first and wait for ingestion.",
                Array.Empty<SourceCitation>());
        }

        // 3. Construct grounded prompt context
        var contextBuilder = new StringBuilder();
        var citations = new List<SourceCitation>();

        foreach (var (chunk, score) in matches)
        {
            contextBuilder.AppendLine($"[Source: {chunk.FileName} | Chunk {chunk.ChunkIndex}]");
            contextBuilder.AppendLine(chunk.Content);
            contextBuilder.AppendLine();

            var excerpt = chunk.Content.Length > 160
                ? chunk.Content[..160] + "..."
                : chunk.Content;

            citations.Add(new SourceCitation(
                chunk.DocumentId,
                chunk.FileName,
                chunk.ChunkIndex,
                Math.Round(score, 4),
                excerpt));
        }

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(
            "You are an enterprise document assistant. Answer the user's question strictly using the provided context. " +
            "Cite sources inline using [Source: FileName | Chunk N]. If the context does not contain the answer, state that clearly.");

        chatHistory.AddUserMessage(
            $"Context:\n{contextBuilder}\nQuestion: {request.Question}");

        // 4. Generate grounded response via Semantic Kernel ChatCompletion
        var completion = await _chatService.GetChatMessageContentAsync(
            chatHistory,
            cancellationToken: cancellationToken);

        return new RagQueryResponse(completion.Content ?? string.Empty, citations);
    }
}
