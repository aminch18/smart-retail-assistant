using System.ComponentModel;
using Microsoft.SemanticKernel;
using SmartRetail.Agentic.Domain.Models;

namespace SmartRetail.Agentic.Application.Plugins;

/// <summary>
/// Plugin for retrieving user profile information.
/// </summary>
public class UserProfilePlugin
{
    /// <summary>
    /// Get user profile with preferences and segments.
    /// </summary>
    /// <param name="userId">The unique identifier for the user.</param>
    /// <returns>User profile information as JSON string.</returns>
    [KernelFunction("GetUserProfile")]
    [Description("Retrieves the user profile including preferences, segments, and membership tier. Use this when the user asks about their profile, preferences, or membership status.")]
    public Task<string> GetUserProfileAsync(
        [Description("The unique identifier for the user")] string userId)
    {
        // Generate fake user profile data
        var profile = new UserProfile
        {
            UserId = userId,
            Name = $"Customer {userId.Substring(0, Math.Min(4, userId.Length)).ToUpper()}",
            Email = $"{userId}@example.com",
            MembershipTier = GetRandomTier(userId),
            Preferences = GetRandomPreferences(userId),
            Segments = GetRandomSegments(userId),
            JoinedDate = DateTime.UtcNow.AddDays(-Random.Shared.Next(30, 730))
        };

        return Task.FromResult(System.Text.Json.JsonSerializer.Serialize(profile, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }

    private static string GetRandomTier(string userId)
    {
        var tiers = new[] { "Bronze", "Silver", "Gold", "Platinum" };
        var index = Math.Abs(userId.GetHashCode()) % tiers.Length;
        return tiers[index];
    }

    private static List<string> GetRandomPreferences(string userId)
    {
        var allPreferences = new[]
        {
            "Organic Products", "Electronics", "Fashion", "Home & Garden",
            "Sports & Outdoors", "Beauty & Personal Care", "Groceries",
            "Pet Supplies", "Books & Media", "Eco-Friendly Products"
        };

        var count = (Math.Abs(userId.GetHashCode()) % 4) + 2;
        return allPreferences
            .OrderBy(x => Guid.NewGuid())
            .Take(count)
            .ToList();
    }

    private static List<string> GetRandomSegments(string userId)
    {
        var allSegments = new[]
        {
            "High-Value Customer", "Frequent Shopper", "Deal Seeker",
            "Premium Buyer", "Seasonal Shopper", "Brand Loyal",
            "New Customer", "Returning Customer", "Mobile Shopper"
        };

        var count = (Math.Abs(userId.GetHashCode()) % 3) + 1;
        return allSegments
            .OrderBy(x => Guid.NewGuid())
            .Take(count)
            .ToList();
    }
}
