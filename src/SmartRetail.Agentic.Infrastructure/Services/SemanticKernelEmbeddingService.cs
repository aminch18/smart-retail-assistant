using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel.Embeddings;
using SmartRetail.Agentic.Domain.Interfaces;

namespace SmartRetail.Agentic.Infrastructure.Services;

/// <summary>
/// Embedding service powered by Semantic Kernel using the local Ollama OpenAI-compatible endpoint.
/// </summary>
public class SemanticKernelEmbeddingService : IEmbeddingService
{
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly ILogger<SemanticKernelEmbeddingService> _logger;

    public SemanticKernelEmbeddingService(
        ITextEmbeddingGenerationService embeddingService,
        ILogger<SemanticKernelEmbeddingService> logger)
    {
        _embeddingService = embeddingService;
        _logger = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var embedding = await _embeddingService.GenerateEmbeddingAsync(text, cancellationToken);
            return embedding.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate embedding for text");
            throw;
        }
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(
        IEnumerable<string> texts,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts.ToList(), cancellationToken);
            return embeddings.Select(e => e.ToArray()).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate embeddings for batch");
            throw;
        }
    }
}
