namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Request model for the chat endpoint.
/// </summary>
public record ChatRequest
{
    /// <summary>
    /// The user's message to the agent.
    /// </summary>
    public required string Message { get; init; }
    
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
}
