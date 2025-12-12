namespace SmartRetail.Agentic.Domain.Models;

/// <summary>
/// Represents a user profile with preferences and segments.
/// </summary>
public record UserProfile
{
    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    public required string UserId { get; init; }
    
    /// <summary>
    /// User's display name.
    /// </summary>
    public required string Name { get; init; }
    
    /// <summary>
    /// User's email address.
    /// </summary>
    public string? Email { get; init; }
    
    /// <summary>
    /// User's membership tier.
    /// </summary>
    public required string MembershipTier { get; init; }
    
    /// <summary>
    /// User's preferences.
    /// </summary>
    public required List<string> Preferences { get; init; }
    
    /// <summary>
    /// Customer segments the user belongs to.
    /// </summary>
    public required List<string> Segments { get; init; }
    
    /// <summary>
    /// Date when the user joined.
    /// </summary>
    public DateTime JoinedDate { get; init; }
}
