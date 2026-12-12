using System.ComponentModel.DataAnnotations;

namespace FridgeRecipe.Api.Contracts;

/// <summary>Ingredients and result limit for a recipe search.</summary>
public sealed record SearchRecipesRequest
{
    /// <summary>Ingredients currently available to the user.</summary>
    [Required, MinLength(1), MaxLength(50)]
    public required IReadOnlyList<string> Ingredients { get; init; }

    /// <summary>Maximum number of ranked matches to return.</summary>
    [Range(1, 20)]
    public int MaxResults { get; init; } = 20;
}
