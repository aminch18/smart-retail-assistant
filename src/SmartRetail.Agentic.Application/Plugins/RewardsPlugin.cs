using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using SmartRetail.Agentic.Application.Agents;
using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Application.Plugins;

/// <summary>
/// Plugin for retrieving rewards and loyalty information.
/// </summary>
public class RewardsPlugin
{
    private readonly IToolCallTracker _toolCallTracker;
    private readonly ILogger<RewardsPlugin> _logger;

    public RewardsPlugin(IToolCallTracker toolCallTracker, ILogger<RewardsPlugin> logger)
    {
        _toolCallTracker = toolCallTracker;
        _logger = logger;
    }

    /// <summary>
    /// Get rewards balance for a user.
    /// </summary>
    /// <param name="userId">The unique identifier for the user.</param>
    /// <returns>Rewards balance information as JSON string.</returns>
    [KernelFunction("GetRewardsBalance")]
    [Description("Retrieves the user's current rewards points balance, tier status, and expiring points. Use this when the user asks about their rewards, points, or loyalty status.")]
    public Task<string> GetRewardsBalanceAsync(
        [Description("The unique identifier for the user")] string userId)
    {
        _toolCallTracker.Record("GetRewardsBalance");
        _logger.LogInformation("Tool call: GetRewardsBalance for user {UserId}", userId);

        // Generate fake rewards data based on userId for consistency
        var hashCode = Math.Abs(userId.GetHashCode());
        var points = (hashCode % 10000) + 500;
        var tier = GetTierFromPoints(points);

        var balance = new RewardsBalance
        {
            UserId = userId,
            Points = points,
            PointsValue = points * 0.01m, // 1 point = $0.01
            ExpiringPoints = (hashCode % 200) + 50,
            ExpirationDate = DateTime.UtcNow.AddDays(30),
            TierStatus = tier,
            PointsToNextTier = GetPointsToNextTier(points, tier)
        };

        return Task.FromResult(System.Text.Json.JsonSerializer.Serialize(balance, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }

    private static string GetTierFromPoints(int points)
    {
        return points switch
        {
            >= 7500 => "Platinum",
            >= 5000 => "Gold",
            >= 2500 => "Silver",
            _ => "Bronze"
        };
    }

    private static int GetPointsToNextTier(int currentPoints, string currentTier)
    {
        return currentTier switch
        {
            "Bronze" => 2500 - currentPoints,
            "Silver" => 5000 - currentPoints,
            "Gold" => 7500 - currentPoints,
            "Platinum" => 0, // Already at highest tier
            _ => 0
        };
    }
}
