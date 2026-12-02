namespace EnterpriseDocAI.Shared.Models;

public sealed record DocumentMetadata(
    Guid Id,
    string FileName,
    string TenantId,
    string ContentType,
    DateTimeOffset UploadedAt,
    string Status);

public sealed record DocumentChunk(
    string ChunkId,
    Guid DocumentId,
    string FileName,
    string TenantId,
    int ChunkIndex,
    string Content,
    float[] Embedding);

public sealed record RagQueryRequest(
    string Question,
    string TenantId = "default",
    int TopK = 4);

public sealed record SourceCitation(
    Guid DocumentId,
    string FileName,
    int ChunkIndex,
    double Score,
    string Excerpt);

public sealed record RagQueryResponse(
    string Answer,
    IReadOnlyList<SourceCitation> Citations);
