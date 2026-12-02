namespace EnterpriseDocAI.Shared.Services;

public static class TextChunker
{
    public static IReadOnlyList<string> ChunkText(string text, int maxChunkSize = 600, int overlap = 100)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        if (maxChunkSize <= overlap)
            throw new ArgumentException("maxChunkSize must be greater than overlap.");

        var normalized = text.Replace("\r\n", "\n").Trim();
        var chunks = new List<string>();
        int start = 0;

        while (start < normalized.Length)
        {
            int length = Math.Min(maxChunkSize, normalized.Length - start);
            chunks.Add(normalized.Substring(start, length).Trim());

            if (start + length >= normalized.Length)
                break;

            start += (maxChunkSize - overlap);
        }

        return chunks;
    }
}
