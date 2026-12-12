using System.ComponentModel.DataAnnotations;

namespace FridgeRecipe.Api.Contracts;

/// <summary>Credentials for requesting a development-only demo JWT.</summary>
public sealed record DemoLoginRequest
{
    /// <summary>Stable demo identity used to associate saved favorites.</summary>
    [Required, MinLength(2), MaxLength(80)]
    [RegularExpression("^[A-Za-z0-9._@-]+$")]
    public required string Username { get; init; }

    /// <summary>Role to include in the demo JWT; supported values are User and Admin.</summary>
    [Required]
    public required string Role { get; init; }
}

/// <summary>A bearer token and its expiration returned by demo login.</summary>
public sealed record DemoLoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string Role);
