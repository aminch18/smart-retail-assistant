namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Request model for ingesting text into memory.
/// </summary>
public record MemoryIngestRequest
{
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
    
    /// <summary>
    /// The text content to ingest into memory.
    /// </summary>
    public required string Text { get; init; }
}
