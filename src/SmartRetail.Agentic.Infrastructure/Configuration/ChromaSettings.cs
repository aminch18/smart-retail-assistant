namespace SmartRetail.Agentic.Infrastructure.Configuration;

/// <summary>
/// Configuration settings for ChromaDB vector store.
/// </summary>
public class ChromaSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Chroma";
    
    /// <summary>
    /// Base endpoint URL for ChromaDB API.
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:8000";
    
    /// <summary>
    /// Collection name prefix for user memory.
    /// </summary>
    public string CollectionPrefix { get; set; } = "user_memory_";
}
