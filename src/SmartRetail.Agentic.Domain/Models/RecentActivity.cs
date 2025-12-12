namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Represents recent user activity.
/// </summary>
public record RecentActivity
{
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
    
    /// <summary>
    /// List of recent activities.
    /// </summary>
    public required List<ActivityItem> Activities { get; init; }
    
    /// <summary>
    /// Total spend in the activity period.
    /// </summary>
    public decimal TotalSpend { get; init; }
    
    /// <summary>
    /// Number of transactions in the period.
    /// </summary>
    public int TransactionCount { get; init; }
}

/// <summary>
/// Represents a single activity item.
/// </summary>
public record ActivityItem
{
    /// <summary>
    /// Type of activity (e.g., "purchase", "return", "reward_redemption").
    /// </summary>
    public required string Type { get; init; }
    
    /// <summary>
    /// Description of the activity.
    /// </summary>
    public required string Description { get; init; }
    
    /// <summary>
    /// Date and time of the activity.
    /// </summary>
    public required DateTime Timestamp { get; init; }
    
    /// <summary>
    /// Amount associated with the activity.
    /// </summary>
    public decimal? Amount { get; init; }
    
    /// <summary>
    /// Points earned or spent.
    /// </summary>
    public int? Points { get; init; }
    
    /// <summary>
    /// Store or channel where activity occurred.
    /// </summary>
    public string? Location { get; init; }
}
