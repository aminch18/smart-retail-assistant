namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Request model for querying memory.
/// </summary>
public record MemoryQueryRequest
{
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
    
    /// <summary>
    /// The query to search for in memory.
    /// </summary>
    public required string Query { get; init; }
}
