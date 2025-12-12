using System.Text.Json;
using System.Text.Json.Serialization;
using SmartRetail.Agentic.Domain.Interfaces;
using SmartRetail.Agentic.Domain.Models;
using SmartRetail.Agentic.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SmartRetail.Agentic API", Version = "v1" });
});

// Add infrastructure services (Semantic Kernel, ChromaDB, etc.)
builder.Services.AddInfrastructure(builder.Configuration);

// Configure JSON serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Correlation ID middleware
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
        ?? Guid.NewGuid().ToString("N");
    
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-Id"] = correlationId;
    
    using (app.Logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
    {
        await next();
    }
});

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithOpenApi();

// Chat endpoint
app.MapPost("/chat", async (
    ChatRequest request,
    IAgentService agentService,
    HttpContext httpContext,
    ILogger<Program> logger) =>
{
    var correlationId = httpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
    
    logger.LogInformation(
        "[{CorrelationId}] Chat request received for user {UserId}",
        correlationId, request.UserId);

    var response = await agentService.ChatAsync(request, correlationId);
    
    logger.LogInformation(
        "[{CorrelationId}] Chat response generated. Tools used: {ToolsUsed}, Confidence: {Confidence}",
        correlationId, string.Join(", ", response.ToolsUsed), response.Confidence);

    return Results.Ok(response);
})
.WithName("Chat")
.WithOpenApi()
.Produces<ChatResponse>(StatusCodes.Status200OK);

// Memory ingest endpoint
app.MapPost("/memory/ingest", async (
    MemoryIngestRequest request,
    IMemoryService memoryService,
    HttpContext httpContext,
    ILogger<Program> logger) =>
{
    var correlationId = httpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
    
    logger.LogInformation(
        "[{CorrelationId}] Memory ingest request for user {UserId}, text length: {Length}",
        correlationId, request.UserId, request.Text.Length);

    var success = await memoryService.IngestAsync(request);
    
    if (success)
    {
        logger.LogInformation(
            "[{CorrelationId}] Memory ingested successfully for user {UserId}",
            correlationId, request.UserId);
        return Results.Ok(new { success = true, message = "Text ingested successfully" });
    }
    else
    {
        logger.LogWarning(
            "[{CorrelationId}] Memory ingestion failed for user {UserId}",
            correlationId, request.UserId);
        return Results.Json(new { success = false, message = "Memory service unavailable" }, statusCode: 503);
    }
})
.WithName("MemoryIngest")
.WithOpenApi()
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status503ServiceUnavailable);

// Memory query endpoint
app.MapPost("/memory/query", async (
    MemoryQueryRequest request,
    IMemoryService memoryService,
    HttpContext httpContext,
    ILogger<Program> logger) =>
{
    var correlationId = httpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
    
    logger.LogInformation(
        "[{CorrelationId}] Memory query request for user {UserId}: {Query}",
        correlationId, request.UserId, request.Query);

    var response = await memoryService.QueryAsync(request);
    
    logger.LogInformation(
        "[{CorrelationId}] Memory query returned {ChunkCount} chunks, available: {Available}",
        correlationId, response.Chunks.Count, response.IsMemoryAvailable);

    return Results.Ok(response);
})
.WithName("MemoryQuery")
.WithOpenApi()
.Produces<MemoryQueryResponse>(StatusCodes.Status200OK);

app.Run();

// Make Program accessible for testing
public partial class Program { }
