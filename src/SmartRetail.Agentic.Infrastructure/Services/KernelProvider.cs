using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using SmartRetail.Agentic.Application.Agents;
using SmartRetail.Agentic.Application.Plugins;
using SmartRetail.Agentic.Infrastructure.Configuration;

namespace SmartRetail.Agentic.Infrastructure.Services;

/// <summary>
/// Builds configured Semantic Kernel instances for agent execution.
/// </summary>
public class KernelProvider : IKernelProvider
{
    private readonly OllamaSettings _settings;
    private readonly ILoggerFactory _loggerFactory;

    public KernelProvider(IOptions<OllamaSettings> settings, ILoggerFactory loggerFactory)
    {
        _settings = settings.Value;
        _loggerFactory = loggerFactory;
    }

    public Kernel CreateKernel(IToolCallTracker tracker)
    {
        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton(_loggerFactory);
        builder.Services.AddOpenAIChatCompletion(
            modelId: _settings.ChatModel,
            endpoint: new Uri(_settings.Endpoint),
            apiKey: _settings.ApiKey);

        var kernel = builder.Build();

        kernel.Plugins.AddFromObject(new UserProfilePlugin(
            tracker,
            _loggerFactory.CreateLogger<UserProfilePlugin>()));

        kernel.Plugins.AddFromObject(new RewardsPlugin(
            tracker,
            _loggerFactory.CreateLogger<RewardsPlugin>()));

        kernel.Plugins.AddFromObject(new ActivityPlugin(
            tracker,
            _loggerFactory.CreateLogger<ActivityPlugin>()));

        return kernel;
    }
}
