using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Domain.Interfaces;

/// <summary>
/// Service for agent-based conversations.
/// </summary>
public interface IAgentService
{
    /// <summary>
    /// Process a chat message and return a structured response.
    /// </summary>
    /// <param name="request">The chat request containing the user message.</param>
    /// <param name="correlationId">Correlation ID for request tracing.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A structured chat response with answer, tools used, and confidence.</returns>
    Task<ChatResponse> ChatAsync(
        ChatRequest request, 
        string correlationId,
        CancellationToken cancellationToken = default);
}
