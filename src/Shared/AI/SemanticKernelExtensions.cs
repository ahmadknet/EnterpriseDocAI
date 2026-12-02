using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;

#pragma warning disable SKEXP0001

namespace EnterpriseDocAI.Shared.AI;

public static class SemanticKernelExtensions
{
    public static IServiceCollection AddEnterpriseSemanticKernel(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var openAiKey = configuration["AI:OpenAIApiKey"];
        var azureEndpoint = configuration["AI:AzureOpenAIEndpoint"];
        var azureKey = configuration["AI:AzureOpenAIApiKey"];
        var chatModel = configuration["AI:ChatModel"] ?? "gpt-4o-mini";
        var embeddingModel = configuration["AI:EmbeddingModel"] ?? "text-embedding-3-small";

        var kernelBuilder = services.AddKernel();

        if (!string.IsNullOrWhiteSpace(azureEndpoint) && !string.IsNullOrWhiteSpace(azureKey))
        {
            kernelBuilder.AddAzureOpenAIChatCompletion(chatModel, azureEndpoint, azureKey);
            kernelBuilder.AddAzureOpenAITextEmbeddingGeneration(embeddingModel, azureEndpoint, azureKey);
        }
        else if (!string.IsNullOrWhiteSpace(openAiKey))
        {
            kernelBuilder.AddOpenAIChatCompletion(chatModel, openAiKey);
            kernelBuilder.AddOpenAITextEmbeddingGeneration(embeddingModel, openAiKey);
        }
        else
        {
            // Fallback local mock implementations so the entire pipeline works offline out-of-the-box
            services.AddSingleton<ITextEmbeddingGenerationService, DeterministicLocalEmbeddingService>();
            services.AddSingleton<IChatCompletionService, GroundedFallbackChatService>();
        }

        return services;
    }
}

public sealed class DeterministicLocalEmbeddingService : ITextEmbeddingGenerationService
{
    public IReadOnlyDictionary<string, object?> Attributes { get; } = new Dictionary<string, object?>();

    public Task<IList<ReadOnlyMemory<float>>> GenerateEmbeddingsAsync(
        IList<string> data,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        IList<ReadOnlyMemory<float>> results = data.Select(Embed).ToList();
        return Task.FromResult(results);
    }

    private static ReadOnlyMemory<float> Embed(string text)
    {
        const int dims = 64;
        var vec = new float[dims];
        var tokens = text.ToLowerInvariant()
            .Split(new[] { ' ', '\n', '\r', '\t', '.', ',', ';', ':', '?', '!' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in tokens)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            int bucket = BitConverter.ToUInt16(hash, 0) % dims;
            float sign = (hash[2] & 1) == 0 ? 1f : -1f;
            vec[bucket] += sign;
        }

        double norm = Math.Sqrt(vec.Sum(v => v * v));
        if (norm > 0)
        {
            for (int i = 0; i < dims; i++)
                vec[i] = (float)(vec[i] / norm);
        }

        return new ReadOnlyMemory<float>(vec);
    }
}

public sealed class GroundedFallbackChatService : IChatCompletionService
{
    public IReadOnlyDictionary<string, object?> Attributes { get; } = new Dictionary<string, object?>();

    public Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        var userPrompt = chatHistory.LastOrDefault(m => m.Role == AuthorRole.User)?.Content ?? string.Empty;
        var response = "[Local Fallback Mode — Configure AI:OpenAIApiKey or AI:AzureOpenAIEndpoint for live LLM responses]\n\n" +
                       "Synthesized answer from retrieved context:\n" + userPrompt;

        IReadOnlyList<ChatMessageContent> list = new List<ChatMessageContent>
        {
            new(AuthorRole.Assistant, response)
        };
        return Task.FromResult(list);
    }

    public async IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null,
        Kernel? kernel = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var result = await GetChatMessageContentsAsync(chatHistory, executionSettings, kernel, cancellationToken);
        yield return new StreamingChatMessageContent(AuthorRole.Assistant, result[0].Content);
    }
}
