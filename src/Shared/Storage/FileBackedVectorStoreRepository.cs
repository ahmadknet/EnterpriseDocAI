using System.Text.Json;
using EnterpriseDocAI.Shared.Models;

namespace EnterpriseDocAI.Shared.Storage;

/// <summary>
/// Thread-safe, file-backed cosine-similarity vector store for zero-dependency local execution.
/// Easily replaceable with Qdrant or Azure AI Search via IVectorStoreRepository.
/// </summary>
public sealed class FileBackedVectorStoreRepository : IVectorStoreRepository
{
    private readonly string _filePath;
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public FileBackedVectorStoreRepository(string filePath)
    {
        _filePath = filePath;
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);
    }

    public async Task UpsertChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            var existing = await LoadAllUnsafeAsync(cancellationToken);
            var incoming = chunks.ToDictionary(c => c.ChunkId, StringComparer.OrdinalIgnoreCase);

            var merged = existing
                .Where(c => !incoming.ContainsKey(c.ChunkId))
                .Concat(incoming.Values)
                .ToList();

            var json = JsonSerializer.Serialize(merged, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json, cancellationToken);
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task<IReadOnlyList<(DocumentChunk Chunk, double Score)>> SearchAsync(
        float[] queryEmbedding,
        string tenantId,
        int topK,
        CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            var all = await LoadAllUnsafeAsync(cancellationToken);
            return all
                .Where(c => string.Equals(c.TenantId, tenantId, StringComparison.OrdinalIgnoreCase))
                .Select(c => (Chunk: c, Score: CosineSimilarity(queryEmbedding, c.Embedding)))
                .OrderByDescending(x => x.Score)
                .Take(topK)
                .ToList();
        }
        finally
        {
            Gate.Release();
        }
    }

    private async Task<List<DocumentChunk>> LoadAllUnsafeAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            return new List<DocumentChunk>();

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
        return JsonSerializer.Deserialize<List<DocumentChunk>>(json) ?? new List<DocumentChunk>();
    }

    public static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length == 0 || b.Length == 0 || a.Length != b.Length)
            return 0.0;

        double dot = 0, normA = 0, normB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        double denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom == 0 ? 0.0 : dot / denom;
    }
}
