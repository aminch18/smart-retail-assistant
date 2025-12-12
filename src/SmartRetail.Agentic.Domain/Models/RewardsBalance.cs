namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Represents a user's rewards balance.
/// </summary>
public record RewardsBalance
{
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
    
    /// <summary>
    /// Current reward points balance.
    /// </summary>
    public required int Points { get; init; }
    
    /// <summary>
    /// Monetary value of the points.
    /// </summary>
    public required decimal PointsValue { get; init; }
    
    /// <summary>
    /// Points expiring soon.
    /// </summary>
    public int ExpiringPoints { get; init; }
    
    /// <summary>
    /// Expiration date for expiring points.
    /// </summary>
    public DateTime? ExpirationDate { get; init; }
    
    /// <summary>
    /// Current tier status.
    /// </summary>
    public required string TierStatus { get; init; }
    
    /// <summary>
    /// Points needed for next tier.
    /// </summary>
    public int PointsToNextTier { get; init; }
}
