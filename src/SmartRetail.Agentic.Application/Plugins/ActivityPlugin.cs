using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using SmartRetail.Agentic.Application.Agents;
using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Application.Plugins;

/// <summary>
/// Plugin for retrieving recent user activity.
/// </summary>
public class ActivityPlugin
{
    private readonly IToolCallTracker _toolCallTracker;
    private readonly ILogger<ActivityPlugin> _logger;

    public ActivityPlugin(IToolCallTracker toolCallTracker, ILogger<ActivityPlugin> logger)
    {
        _toolCallTracker = toolCallTracker;
        _logger = logger;
    }

    /// <summary>
    /// Get recent activity for a user.
    /// </summary>
    /// <param name="userId">The unique identifier for the user.</param>
    /// <returns>Recent activity information as JSON string.</returns>
    [KernelFunction("GetRecentActivity")]
    [Description("Retrieves the user's recent purchase history and activity. Use this when the user asks about their recent orders, purchases, or transaction history.")]
    public Task<string> GetRecentActivityAsync(
        [Description("The unique identifier for the user")] string userId)
    {
        _toolCallTracker.Record("GetRecentActivity");
        _logger.LogInformation("Tool call: GetRecentActivity for user {UserId}", userId);

        // Generate fake activity data
        var activities = GenerateFakeActivities(userId);
        
        var recentActivity = new RecentActivity
        {
            UserId = userId,
            Activities = activities,
            TotalSpend = activities.Where(a => a.Amount.HasValue && a.Type == "purchase")
                                   .Sum(a => a.Amount!.Value),
            TransactionCount = activities.Count(a => a.Type == "purchase")
        };

        return Task.FromResult(System.Text.Json.JsonSerializer.Serialize(recentActivity, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }

    private static List<ActivityItem> GenerateFakeActivities(string userId)
    {
        var hashCode = Math.Abs(userId.GetHashCode());
        var random = new Random(hashCode);
        
        var products = new[]
        {
            ("Organic Coffee Beans", 24.99m),
            ("Wireless Earbuds", 79.99m),
            ("Running Shoes", 129.99m),
            ("Vitamin Supplements", 34.99m),
            ("Smart Water Bottle", 45.99m),
            ("Yoga Mat Premium", 59.99m),
            ("Protein Powder", 54.99m),
            ("Bluetooth Speaker", 89.99m),
            ("Kitchen Blender", 149.99m),
            ("Fitness Tracker", 199.99m)
        };

        var stores = new[] { "Downtown Store", "Mall Location", "Online", "Express Pickup", "Mobile App" };

        var activities = new List<ActivityItem>();
        var activityCount = random.Next(3, 8);

        for (int i = 0; i < activityCount; i++)
        {
            var product = products[random.Next(products.Length)];
            var daysAgo = random.Next(1, 30);
            var points = (int)(product.Item2 * 10);

            activities.Add(new ActivityItem
            {
                Type = "purchase",
                Description = $"Purchased {product.Item1}",
                Timestamp = DateTime.UtcNow.AddDays(-daysAgo).AddHours(-random.Next(1, 12)),
                Amount = product.Item2,
                Points = points,
                Location = stores[random.Next(stores.Length)]
            });
        }

        // Add a reward redemption occasionally
        if (hashCode % 3 == 0)
        {
            activities.Add(new ActivityItem
            {
                Type = "reward_redemption",
                Description = "Redeemed 500 points for $5 discount",
                Timestamp = DateTime.UtcNow.AddDays(-random.Next(1, 15)),
                Points = -500,
                Location = "Online"
            });
        }

        return activities.OrderByDescending(a => a.Timestamp).ToList();
    }
}
