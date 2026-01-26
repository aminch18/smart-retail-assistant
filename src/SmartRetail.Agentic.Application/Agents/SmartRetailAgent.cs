using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using SmartRetail.Agentic.Domain.Interfaces;
using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Application.Agents;

/// <summary>
/// Primary conversational agent using Semantic Kernel with local Ollama models.
/// </summary>
public class SmartRetailAgent : IAgentService
{
    private readonly IKernelProvider _kernelProvider;
    private readonly IMemoryService _memoryService;
    private readonly ILogger<SmartRetailAgent> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SmartRetailAgent(
        IKernelProvider kernelProvider,
        IMemoryService memoryService,
        ILogger<SmartRetailAgent> logger)
    {
        _kernelProvider = kernelProvider;
        _memoryService = memoryService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ChatResponse> ChatAsync(
        ChatRequest request,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var tracker = new ToolCallTracker();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(90));

        try
        {
            _logger.LogInformation(
                "[{CorrelationId}] Processing chat request for user {UserId}",
                correlationId, request.UserId);

            var memoryContext = await GetMemoryContextAsync(request.UserId, request.Message, timeoutCts.Token);
            var systemPrompt = BuildSystemPrompt(request.UserId, memoryContext);

            var kernel = _kernelProvider.CreateKernel(tracker);
            var chatCompletion = kernel.GetRequiredService<IChatCompletionService>();

            var chatHistory = new ChatHistory();
            chatHistory.AddSystemMessage(systemPrompt);
            chatHistory.AddUserMessage(request.Message);

            var settings = new OpenAIPromptExecutionSettings
            {
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions,
                Temperature = 0.2
            };

            var response = await chatCompletion.GetChatMessageContentAsync(
                chatHistory,
                settings,
                kernel,
                timeoutCts.Token);

            stopwatch.Stop();

            var parsed = TryParseAgentResponse(response.Content ?? string.Empty);
            var toolsUsed = tracker.ToolsUsed.ToList();
            var confidence = DetermineConfidence(toolsUsed, parsed?.Confidence);

            _logger.LogInformation(
                "[{CorrelationId}] Chat completed in {ElapsedMs}ms. Tools used: {ToolsUsed}",
                correlationId, stopwatch.ElapsedMilliseconds, string.Join(", ", toolsUsed));

            return new ChatResponse
            {
                Answer = parsed?.Answer ?? response.Content ?? string.Empty,
                ToolsUsed = toolsUsed,
                Confidence = confidence
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "[{CorrelationId}] Error processing chat request after {ElapsedMs}ms",
                correlationId, stopwatch.ElapsedMilliseconds);

            return new ChatResponse
            {
                Answer = "I apologize, but I encountered an error processing your request. Please try again.",
                ToolsUsed = tracker.ToolsUsed.ToList(),
                Confidence = ConfidenceLevel.Low
            };
        }
    }

    private string BuildSystemPrompt(string userId, string? memoryContext)
    {
        var prompt = $"""
            You are a helpful retail assistant for SmartRetail.
            Current User ID: {userId}

            You help customers with their profile, rewards, and purchase history.

            IMPORTANT: When the user asks about:
            - Rewards, points, balance, loyalty, tier → Use the GetRewardsBalance tool
            - Profile, preferences, account, membership → Use the GetUserProfile tool
            - Orders, purchases, history, recent activity → Use the GetRecentActivity tool

            Always use the appropriate tool to get real data before responding.
            After receiving tool results, provide a friendly, personalized response.

            RESPONSE FORMAT (STRICT JSON ONLY):
            {
              \"answer\": \"string\",
              \"toolsUsed\": [\"string\"],
              \"confidence\": \"low | medium | high\"
            }
            """;

        if (!string.IsNullOrWhiteSpace(memoryContext))
        {
            prompt += $"\n\nAdditional context from user's history:\n{memoryContext}";
        }

        return prompt;
    }

    private static ConfidenceLevel DetermineConfidence(List<string> toolsUsed, ConfidenceLevel? modelConfidence)
    {
        if (modelConfidence.HasValue)
        {
            return modelConfidence.Value;
        }

        if (toolsUsed.Count > 0)
        {
            return ConfidenceLevel.High;
        }

        return ConfidenceLevel.Medium;
    }

    private static ParsedAgentResponse? TryParseAgentResponse(string content)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<ParsedAgentResponse>(content, JsonOptions);
            return parsed?.Answer is null ? null : parsed;
        }
        catch
        {
            return null;
        }
    }

    private async Task<string?> GetMemoryContextAsync(
        string userId,
        string query,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!await _memoryService.IsAvailableAsync(cancellationToken))
            {
                return null;
            }

            var result = await _memoryService.QueryAsync(
                new MemoryQueryRequest { UserId = userId, Query = query },
                cancellationToken);

            return result.Chunks.Count > 0
                ? string.Join("\n---\n", result.Chunks.Select(c => c.Text))
                : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Memory context lookup failed for user {UserId}", userId);
            return null;
        }
    }

    private sealed record ParsedAgentResponse(
        string Answer,
        List<string> ToolsUsed,
        ConfidenceLevel Confidence);
}
