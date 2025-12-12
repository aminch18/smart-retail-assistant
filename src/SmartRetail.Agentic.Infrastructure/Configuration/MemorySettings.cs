namespace SmartRetail.Agentic.Infrastructure.Configuration;

/// <summary>
/// Configuration settings for RAG memory retrieval.
/// </summary>
public class MemorySettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Memory";
    
    /// <summary>
    /// Number of top results to retrieve from vector search.
    /// </summary>
    public int TopK { get; set; } = 3;
    
    /// <summary>
    /// Maximum chunk size in characters when splitting text.
    /// </summary>
    public int ChunkSize { get; set; } = 500;
    
    /// <summary>
    /// Overlap between chunks in characters.
    /// </summary>
    public int ChunkOverlap { get; set; } = 50;
    
    /// <summary>
    /// Minimum relevance score for retrieved chunks (0.0-1.0).
    /// </summary>
    public double MinRelevanceScore { get; set; } = 0.5;
}
