namespace SmartRetail.Agentic.Infrastructure.Configuration;

/// <summary>
/// Configuration settings for Ollama LLM service.
/// </summary>
public class OllamaSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Ollama";
    
    /// <summary>
    /// Base endpoint URL for Ollama API.
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:11434/v1";
    
    /// <summary>
    /// Model ID for chat completions.
    /// </summary>
    public string ChatModel { get; set; } = "llama3";
    
    /// <summary>
    /// Model ID for embeddings.
    /// </summary>
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    
    /// <summary>
    /// Placeholder API key (required by some clients but not used by Ollama).
    /// </summary>
    public string ApiKey { get; set; } = "ollama";
}
