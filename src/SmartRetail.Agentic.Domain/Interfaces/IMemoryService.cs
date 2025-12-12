using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Domain.Interfaces;

/// <summary>
/// Service for RAG memory operations.
/// </summary>
public interface IMemoryService
{
    /// <summary>
    /// Ingest text into the user's memory collection.
    /// </summary>
    /// <param name="request">The ingest request containing user ID and text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if ingestion was successful.</returns>
    Task<bool> IngestAsync(
        MemoryIngestRequest request, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Query the user's memory for relevant context.
    /// </summary>
    /// <param name="request">The query request containing user ID and query text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Memory query response with relevant chunks.</returns>
    Task<MemoryQueryResponse> QueryAsync(
        MemoryQueryRequest request, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Check if the memory service is available.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the memory service is available.</returns>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}
