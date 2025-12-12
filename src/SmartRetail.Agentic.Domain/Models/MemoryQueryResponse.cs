namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Response model for memory queries.
/// </summary>
public record MemoryQueryResponse
{
    /// <summary>
    /// List of relevant text chunks retrieved from memory.
    /// </summary>
    public required List<MemoryChunk> Chunks { get; init; }
    
    /// <summary>
    /// Whether the memory service is available.
    /// </summary>
    public bool IsMemoryAvailable { get; init; } = true;
}

/// <summary>
/// Represents a chunk of text stored in memory.
/// </summary>
public record MemoryChunk
{
    /// <summary>
    /// The text content of the chunk.
    /// </summary>
    public required string Text { get; init; }
    
    /// <summary>
    /// Relevance score of the chunk to the query.
    /// </summary>
    public double Score { get; init; }
    
    /// <summary>
    /// Optional metadata associated with the chunk.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}
