using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using SmartRetail.Agentic.Application.Agents;
using SmartRetail.Agentic.Domain.Interfaces;
using SmartRetail.Agentic.Infrastructure.Configuration;
using SmartRetail.Agentic.Infrastructure.Services;

namespace SmartRetail.Agentic.Infrastructure;

/// <summary>
/// Extension methods for configuring infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Add infrastructure services to the DI container.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind configuration
        services.Configure<OllamaSettings>(configuration.GetSection(OllamaSettings.SectionName));
        services.Configure<ChromaSettings>(configuration.GetSection(ChromaSettings.SectionName));
        services.Configure<MemorySettings>(configuration.GetSection(MemorySettings.SectionName));

        // Register Semantic Kernel services
        var ollamaSettings = configuration.GetSection(OllamaSettings.SectionName).Get<OllamaSettings>() ?? new OllamaSettings();
        services.AddOpenAITextEmbeddingGeneration(
            modelId: ollamaSettings.EmbeddingModel,
            endpoint: new Uri(ollamaSettings.Endpoint),
            apiKey: ollamaSettings.ApiKey);

        // Register HTTP clients
        services.AddHttpClient<IMemoryService, ChromaMemoryService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        // Register agent and kernel provider
        services.AddSingleton<IKernelProvider, KernelProvider>();
        services.AddTransient<IAgentService, SmartRetailAgent>();

        // Register embedding service
        services.AddScoped<IEmbeddingService, SemanticKernelEmbeddingService>();

        return services;
    }
}
