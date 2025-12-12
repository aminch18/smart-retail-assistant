namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Structured response from the agent.
/// </summary>
public record ChatResponse
{
    /// <summary>
    /// The agent's answer to the user's query.
    /// </summary>
    public required string Answer { get; init; }
    
    /// <summary>
    /// List of tools/plugins that were used to generate the response.
    /// </summary>
    public required List<string> ToolsUsed { get; init; }
    
    /// <summary>
    /// Confidence level of the response.
    /// </summary>
    public required ConfidenceLevel Confidence { get; init; }
}

/// <summary>
/// Confidence level enumeration.
/// </summary>
public enum ConfidenceLevel
{
    Low,
    Medium,
    High
}
