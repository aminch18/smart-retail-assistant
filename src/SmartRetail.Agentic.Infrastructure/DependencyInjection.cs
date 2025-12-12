using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartRetail.Agentic.Application.Services;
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

        // Register HTTP clients
        services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>();
        services.AddHttpClient<IMemoryService, ChromaMemoryService>();
        
        // Register AgentService with its own HttpClient
        services.AddHttpClient<IAgentService, AgentService>();

        return services;
    }
}
