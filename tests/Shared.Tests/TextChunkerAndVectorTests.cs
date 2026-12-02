using EnterpriseDocAI.Shared.Models;
using EnterpriseDocAI.Shared.Services;
using EnterpriseDocAI.Shared.Storage;
using Xunit;

namespace EnterpriseDocAI.Shared.Tests;

public sealed class TextChunkerAndVectorTests
{
    [Fact]
    public void ChunkText_SplitsLongTextWithOverlap()
    {
        var input = new string('A', 1200);
        var chunks = TextChunker.ChunkText(input, maxChunkSize: 500, overlap: 100);

        Assert.Equal(3, chunks.Count);
        Assert.Equal(500, chunks[0].Length);
    }

    [Fact]
    public void CosineSimilarity_IdenticalVectors_ReturnsOne()
    {
        var vec = new[] { 0.6f, 0.8f };
        var similarity = FileBackedVectorStoreRepository.CosineSimilarity(vec, vec);

        Assert.Equal(1.0, similarity, precision: 5);
    }

    [Fact]
    public async Task FileBackedVectorStore_FiltersByTenant()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"vectors-{Guid.NewGuid()}.json");
        try
        {
            var repo = new FileBackedVectorStoreRepository(tempFile);
            await repo.UpsertChunksAsync(new[]
            {
                new DocumentChunk("1", Guid.NewGuid(), "a.txt", "tenant-a", 0, "Alpha", new[] { 1f, 0f }),
                new DocumentChunk("2", Guid.NewGuid(), "b.txt", "tenant-b", 0, "Beta", new[] { 1f, 0f })
            });

            var results = await repo.SearchAsync(new[] { 1f, 0f }, "tenant-a", topK: 5);

            Assert.Single(results);
            Assert.Equal("Alpha", results[0].Chunk.Content);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
