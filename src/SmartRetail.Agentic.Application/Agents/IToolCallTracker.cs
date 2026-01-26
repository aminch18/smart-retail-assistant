namespace SmartRetail.Agentic.Application.Agents;

/// <summary>
/// Tracks tool invocations during an agent run.
/// </summary>
public interface IToolCallTracker
{
    /// <summary>
    /// Record a tool call by name.
    /// </summary>
    void Record(string toolName);

    /// <summary>
    /// Get the tools used so far.
    /// </summary>
    IReadOnlyList<string> ToolsUsed { get; }
}
