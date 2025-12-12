using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartRetail.Agentic.Domain.Interfaces;
using SmartRetail.Agentic.Domain.Models;
using SmartRetail.Agentic.Infrastructure.Configuration;

namespace SmartRetail.Agentic.Infrastructure.Services;

/// <summary>
/// Memory service implementation using ChromaDB for vector storage.
/// </summary>
public class ChromaMemoryService : IMemoryService
{
    private readonly HttpClient _httpClient;
    private readonly ChromaSettings _chromaSettings;
    private readonly MemorySettings _memorySettings;
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<ChromaMemoryService> _logger;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ChromaMemoryService(
        HttpClient httpClient,
        IOptions<ChromaSettings> chromaSettings,
        IOptions<MemorySettings> memorySettings,
        IEmbeddingService embeddingService,
        ILogger<ChromaMemoryService> logger)
    {
        _httpClient = httpClient;
        _chromaSettings = chromaSettings.Value;
        _memorySettings = memorySettings.Value;
        _embeddingService = embeddingService;
        _logger = logger;
        
        _httpClient.BaseAddress = new Uri(_chromaSettings.Endpoint);
    }

    /// <inheritdoc />
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/v1/heartbeat", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ChromaDB health check failed");
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> IngestAsync(
        MemoryIngestRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Ingesting text for user {UserId}, length: {Length}",
                request.UserId, request.Text.Length);

            // Ensure collection exists
            var collectionId = await GetOrCreateCollectionAsync(request.UserId, cancellationToken);
            if (string.IsNullOrEmpty(collectionId))
            {
                _logger.LogError("Failed to get or create collection for user {UserId}", request.UserId);
                return false;
            }

            // Chunk the text
            var chunks = ChunkText(request.Text);
            _logger.LogDebug("Text split into {ChunkCount} chunks", chunks.Count);

            // Generate embeddings for all chunks
            var embeddings = await _embeddingService.GenerateEmbeddingsAsync(chunks, cancellationToken);

            // Add to ChromaDB
            var addRequest = new
            {
                ids = chunks.Select((_, i) => $"{request.UserId}_{DateTime.UtcNow.Ticks}_{i}").ToList(),
                embeddings = embeddings.Select(e => e.ToList()).ToList(),
                documents = chunks,
                metadatas = chunks.Select(_ => new Dictionary<string, string>
                {
                    ["userId"] = request.UserId,
                    ["timestamp"] = DateTime.UtcNow.ToString("O")
                }).ToList()
            };

            var response = await _httpClient.PostAsync(
                $"/api/v1/collections/{collectionId}/add",
                new StringContent(JsonSerializer.Serialize(addRequest, JsonOptions), Encoding.UTF8, "application/json"),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Failed to add documents to ChromaDB: {Error}", error);
                return false;
            }

            _logger.LogInformation("Successfully ingested {ChunkCount} chunks for user {UserId}",
                chunks.Count, request.UserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to ingest text for user {UserId}", request.UserId);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<MemoryQueryResponse> QueryAsync(
        MemoryQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!await IsAvailableAsync(cancellationToken))
            {
                return new MemoryQueryResponse
                {
                    Chunks = new List<MemoryChunk>(),
                    IsMemoryAvailable = false
                };
            }

            _logger.LogInformation("Querying memory for user {UserId}: {Query}",
                request.UserId, request.Query);

            // Get collection
            var collectionId = await GetCollectionIdAsync(request.UserId, cancellationToken);
            if (string.IsNullOrEmpty(collectionId))
            {
                _logger.LogDebug("No collection found for user {UserId}", request.UserId);
                return new MemoryQueryResponse
                {
                    Chunks = new List<MemoryChunk>(),
                    IsMemoryAvailable = true
                };
            }

            // Generate embedding for query
            var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Query, cancellationToken);

            // Query ChromaDB
            var queryRequest = new
            {
                query_embeddings = new List<List<float>> { queryEmbedding.ToList() },
                n_results = _memorySettings.TopK,
                include = new[] { "documents", "distances", "metadatas" }
            };

            var response = await _httpClient.PostAsync(
                $"/api/v1/collections/{collectionId}/query",
                new StringContent(JsonSerializer.Serialize(queryRequest, JsonOptions), Encoding.UTF8, "application/json"),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Failed to query ChromaDB: {Error}", error);
                return new MemoryQueryResponse
                {
                    Chunks = new List<MemoryChunk>(),
                    IsMemoryAvailable = true
                };
            }

            var result = await response.Content.ReadFromJsonAsync<ChromaQueryResponse>(JsonOptions, cancellationToken);
            
            var chunks = new List<MemoryChunk>();
            if (result?.Documents != null && result.Documents.Count > 0 && result.Documents[0] != null)
            {
                for (int i = 0; i < result.Documents[0].Count; i++)
                {
                    var distance = result.Distances?[0]?[i] ?? 0;
                    // Convert distance to similarity score (ChromaDB uses L2 distance)
                    var score = 1.0 / (1.0 + distance);
                    
                    if (score >= _memorySettings.MinRelevanceScore)
                    {
                        chunks.Add(new MemoryChunk
                        {
                            Text = result.Documents[0][i] ?? string.Empty,
                            Score = score,
                            Metadata = result.Metadatas?[0]?[i]
                        });
                    }
                }
            }

            _logger.LogInformation("Found {ChunkCount} relevant chunks for user {UserId}",
                chunks.Count, request.UserId);

            return new MemoryQueryResponse
            {
                Chunks = chunks,
                IsMemoryAvailable = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to query memory for user {UserId}", request.UserId);
            return new MemoryQueryResponse
            {
                Chunks = new List<MemoryChunk>(),
                IsMemoryAvailable = false
            };
        }
    }

    private List<string> ChunkText(string text)
    {
        var chunks = new List<string>();
        var chunkSize = _memorySettings.ChunkSize;
        var overlap = _memorySettings.ChunkOverlap;

        if (text.Length <= chunkSize)
        {
            chunks.Add(text);
            return chunks;
        }

        var start = 0;
        while (start < text.Length)
        {
            var length = Math.Min(chunkSize, text.Length - start);
            var chunk = text.Substring(start, length);
            
            // Try to break at sentence or word boundary
            if (start + length < text.Length)
            {
                var lastPeriod = chunk.LastIndexOf('.');
                var lastSpace = chunk.LastIndexOf(' ');
                
                if (lastPeriod > chunkSize / 2)
                {
                    chunk = chunk.Substring(0, lastPeriod + 1);
                }
                else if (lastSpace > chunkSize / 2)
                {
                    chunk = chunk.Substring(0, lastSpace);
                }
            }
            
            chunks.Add(chunk.Trim());
            start += chunk.Length - overlap;
            
            if (start <= 0) start = chunkSize; // Prevent infinite loop
        }

        return chunks;
    }

    private async Task<string?> GetOrCreateCollectionAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var collectionName = $"{_chromaSettings.CollectionPrefix}{SanitizeCollectionName(userId)}";
        
        try
        {
            // Try to get existing collection
            var existingId = await GetCollectionIdAsync(userId, cancellationToken);
            if (!string.IsNullOrEmpty(existingId))
            {
                return existingId;
            }

            // Create new collection
            var createRequest = new
            {
                name = collectionName,
                metadata = new Dictionary<string, string>
                {
                    ["userId"] = userId,
                    ["created"] = DateTime.UtcNow.ToString("O")
                }
            };

            var response = await _httpClient.PostAsync(
                "/api/v1/collections",
                new StringContent(JsonSerializer.Serialize(createRequest, JsonOptions), Encoding.UTF8, "application/json"),
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ChromaCollectionResponse>(JsonOptions, cancellationToken);
                return result?.Id;
            }

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to create collection: {Error}", error);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get or create collection for user {UserId}", userId);
            return null;
        }
    }

    private async Task<string?> GetCollectionIdAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var collectionName = $"{_chromaSettings.CollectionPrefix}{SanitizeCollectionName(userId)}";
        
        try
        {
            var response = await _httpClient.GetAsync(
                $"/api/v1/collections/{collectionName}",
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ChromaCollectionResponse>(JsonOptions, cancellationToken);
                return result?.Id;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static string SanitizeCollectionName(string name)
    {
        // ChromaDB collection names must be alphanumeric with underscores
        return new string(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
    }

    private record ChromaCollectionResponse(string Id, string Name);
    
    private record ChromaQueryResponse(
        List<List<string?>>? Documents,
        List<List<double>>? Distances,
        List<List<Dictionary<string, string>?>>? Metadatas);
}
