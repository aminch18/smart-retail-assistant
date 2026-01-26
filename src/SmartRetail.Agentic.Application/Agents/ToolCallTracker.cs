namespace SmartRetail.Agentic.Application.Agents;

/// <summary>
/// Default tool call tracker implementation.
/// </summary>
public sealed class ToolCallTracker : IToolCallTracker
{
    private readonly List<string> _toolsUsed = new();

    /// <inheritdoc />
    public IReadOnlyList<string> ToolsUsed => _toolsUsed;

    /// <inheritdoc />
    public void Record(string toolName)
    {
        if (!string.IsNullOrWhiteSpace(toolName))
        {
            _toolsUsed.Add(toolName);
        }
    }
}
