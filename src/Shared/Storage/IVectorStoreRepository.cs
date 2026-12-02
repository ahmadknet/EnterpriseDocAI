using EnterpriseDocAI.Shared.Models;

namespace EnterpriseDocAI.Shared.Storage;

public interface IVectorStoreRepository
{
    Task UpsertChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(DocumentChunk Chunk, double Score)>> SearchAsync(
        float[] queryEmbedding,
        string tenantId,
        int topK,
        CancellationToken cancellationToken = default);
}
