using Microsoft.SemanticKernel;

namespace SmartRetail.Agentic.Application.Agents;

/// <summary>
/// Provides configured Semantic Kernel instances.
/// </summary>
public interface IKernelProvider
{
    /// <summary>
    /// Create a kernel for an agent run, wiring in tool tracking.
    /// </summary>
    Kernel CreateKernel(IToolCallTracker tracker);
}
