using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartRetail.Agentic.Domain.Interfaces;
using SmartRetail.Agentic.Domain.Models;
using SmartRetail.Agentic.Infrastructure.Configuration;
using SmartRetail.Agentic.Application.Plugins;

namespace SmartRetail.Agentic.Infrastructure.Services;

/// <summary>
/// Agent service that calls Ollama's native API directly for proper tool calling support.
/// </summary>
public class AgentService : IAgentService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryService _memoryService;
    private readonly UserProfilePlugin _userProfilePlugin;
    private readonly RewardsPlugin _rewardsPlugin;
    private readonly ActivityPlugin _activityPlugin;
    private readonly ILogger<AgentService> _logger;
    private readonly OllamaSettings _settings;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AgentService(
        HttpClient httpClient,
        IMemoryService memoryService,
        UserProfilePlugin userProfilePlugin,
        RewardsPlugin rewardsPlugin,
        ActivityPlugin activityPlugin,
        IOptions<OllamaSettings> settings,
        ILogger<AgentService> logger)
    {
        _httpClient = httpClient;
        _memoryService = memoryService;
        _userProfilePlugin = userProfilePlugin;
        _rewardsPlugin = rewardsPlugin;
        _activityPlugin = activityPlugin;
        _settings = settings.Value;
        _logger = logger;
        
        _httpClient.BaseAddress = new Uri(_settings.Endpoint);
        _httpClient.Timeout = TimeSpan.FromMinutes(2);
    }

    /// <inheritdoc />
    public async Task<ChatResponse> ChatAsync(
        ChatRequest request,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var toolsUsed = new List<string>();
        var toolResults = new Dictionary<string, object>();

        try
        {
            _logger.LogInformation(
                "[{CorrelationId}] Processing chat request for user {UserId}",
                correlationId, request.UserId);

            // Get memory context
            var memoryContext = await GetMemoryContextAsync(request.UserId, request.Message, cancellationToken);

            // Build system prompt
            var systemPrompt = BuildSystemPrompt(request.UserId, memoryContext);

            // Step 1: Ask LLM with tools - it will decide which to call
            var messages = new List<OllamaMessage>
            {
                new() { Role = "system", Content = systemPrompt },
                new() { Role = "user", Content = request.Message }
            };

            var chatRequest = new OllamaChatRequest
            {
                Model = _settings.ChatModel,
                Messages = messages,
                Tools = GetToolDefinitions(),
                Stream = false
            };

            _logger.LogDebug("[{CorrelationId}] Sending request to Ollama with tools", correlationId);

            var response = await _httpClient.PostAsJsonAsync("/api/chat", chatRequest, JsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();

            var chatResponse = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, cancellationToken);

            // Step 2: Check if LLM wants to call tools
            if (chatResponse?.Message?.ToolCalls?.Count > 0)
            {
                _logger.LogInformation(
                    "[{CorrelationId}] LLM requested {ToolCount} tool calls",
                    correlationId, chatResponse.Message.ToolCalls.Count);

                // Execute each tool call
                foreach (var toolCall in chatResponse.Message.ToolCalls)
                {
                    var toolName = toolCall.Function.Name;
                    var toolStopwatch = Stopwatch.StartNew();

                    _logger.LogInformation("[{CorrelationId}] Executing tool: {ToolName}", correlationId, toolName);

                    var result = await ExecuteToolAsync(toolName, toolCall.Function.Arguments, request.UserId);
                    
                    toolStopwatch.Stop();
                    toolsUsed.Add(toolName);
                    toolResults[toolName] = result;

                    _logger.LogInformation(
                        "[{CorrelationId}] Tool {ToolName} completed in {ElapsedMs}ms",
                        correlationId, toolName, toolStopwatch.ElapsedMilliseconds);
                }

                // Step 3: Send tool results back to LLM for final response
                messages.Add(chatResponse.Message);

                foreach (var (toolName, result) in toolResults)
                {
                    messages.Add(new OllamaMessage
                    {
                        Role = "tool",
                        Content = JsonSerializer.Serialize(result, JsonOptions)
                    });
                }

                // Get final response without tools
                var followUpRequest = new OllamaChatRequest
                {
                    Model = _settings.ChatModel,
                    Messages = messages,
                    Stream = false
                };

                var followUpResponse = await _httpClient.PostAsJsonAsync("/api/chat", followUpRequest, JsonOptions, cancellationToken);
                followUpResponse.EnsureSuccessStatusCode();

                chatResponse = await followUpResponse.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, cancellationToken);
            }

            stopwatch.Stop();

            _logger.LogInformation(
                "[{CorrelationId}] Chat completed in {ElapsedMs}ms. Tools used: {ToolsUsed}",
                correlationId, stopwatch.ElapsedMilliseconds, string.Join(", ", toolsUsed));

            var confidence = toolsUsed.Count > 0 ? ConfidenceLevel.High : ConfidenceLevel.Medium;

            return new ChatResponse
            {
                Answer = chatResponse?.Message?.Content ?? "I couldn't generate a response.",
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
                ToolsUsed = toolsUsed,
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
            """;

        if (!string.IsNullOrEmpty(memoryContext))
        {
            prompt += $"\n\nAdditional context from user's history:\n{memoryContext}";
        }

        return prompt;
    }

    private static List<OllamaTool> GetToolDefinitions() => new()
    {
        new OllamaTool
        {
            Type = "function",
            Function = new OllamaFunction
            {
                Name = "GetUserProfile",
                Description = "Get the user's profile including preferences, membership tier, and segment",
                Parameters = new OllamaParameters
                {
                    Type = "object",
                    Properties = new Dictionary<string, OllamaProperty>
                    {
                        ["userId"] = new() { Type = "string", Description = "The user ID" }
                    },
                    Required = new[] { "userId" }
                }
            }
        },
        new OllamaTool
        {
            Type = "function",
            Function = new OllamaFunction
            {
                Name = "GetRewardsBalance",
                Description = "Get the user's rewards points balance, tier, and expiring points",
                Parameters = new OllamaParameters
                {
                    Type = "object",
                    Properties = new Dictionary<string, OllamaProperty>
                    {
                        ["userId"] = new() { Type = "string", Description = "The user ID" }
                    },
                    Required = new[] { "userId" }
                }
            }
        },
        new OllamaTool
        {
            Type = "function",
            Function = new OllamaFunction
            {
                Name = "GetRecentActivity",
                Description = "Get the user's recent purchases, orders, and transaction history",
                Parameters = new OllamaParameters
                {
                    Type = "object",
                    Properties = new Dictionary<string, OllamaProperty>
                    {
                        ["userId"] = new() { Type = "string", Description = "The user ID" }
                    },
                    Required = new[] { "userId" }
                }
            }
        }
    };

    private async Task<object> ExecuteToolAsync(string toolName, Dictionary<string, object>? args, string userId)
    {
        // Extract userId from args if present, otherwise use context userId
        if (args != null && args.TryGetValue("userId", out var argUserId))
        {
            userId = argUserId.ToString() ?? userId;
        }

        return toolName switch
        {
            "GetUserProfile" => await _userProfilePlugin.GetUserProfileAsync(userId),
            "GetRewardsBalance" => await _rewardsPlugin.GetRewardsBalanceAsync(userId),
            "GetRecentActivity" => await _activityPlugin.GetRecentActivityAsync(userId),
            _ => new { error = $"Unknown tool: {toolName}" }
        };
    }

    private async Task<string?> GetMemoryContextAsync(string userId, string query, CancellationToken cancellationToken)
    {
        try
        {
            if (!await _memoryService.IsAvailableAsync(cancellationToken))
                return null;

            var result = await _memoryService.QueryAsync(
                new MemoryQueryRequest { UserId = userId, Query = query },
                cancellationToken);

            return result.Chunks.Count > 0
                ? string.Join("\n---\n", result.Chunks.Select(c => c.Text))
                : null;
        }
        catch
        {
            return null;
        }
    }
}

#region Ollama API Models

public class OllamaChatRequest
{
    public string Model { get; set; } = "";
    public List<OllamaMessage> Messages { get; set; } = new();
    public List<OllamaTool>? Tools { get; set; }
    public bool Stream { get; set; }
}

public class OllamaMessage
{
    public string Role { get; set; } = "";
    public string? Content { get; set; }
    
    [JsonPropertyName("tool_calls")]
    public List<OllamaToolCall>? ToolCalls { get; set; }
}

public class OllamaToolCall
{
    public OllamaFunctionCall Function { get; set; } = new();
}

public class OllamaFunctionCall
{
    public string Name { get; set; } = "";
    public Dictionary<string, object>? Arguments { get; set; }
}

public class OllamaTool
{
    public string Type { get; set; } = "function";
    public OllamaFunction Function { get; set; } = new();
}

public class OllamaFunction
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public OllamaParameters Parameters { get; set; } = new();
}

public class OllamaParameters
{
    public string Type { get; set; } = "object";
    public Dictionary<string, OllamaProperty> Properties { get; set; } = new();
    public string[]? Required { get; set; }
}

public class OllamaProperty
{
    public string Type { get; set; } = "string";
    public string Description { get; set; } = "";
}

public class OllamaChatResponse
{
    public string Model { get; set; } = "";
    public OllamaMessage Message { get; set; } = new();
    public bool Done { get; set; }
}

#endregion
