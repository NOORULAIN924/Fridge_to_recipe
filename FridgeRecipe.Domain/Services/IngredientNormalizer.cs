namespace FridgeRecipe.Domain.Services;

public sealed class IngredientNormalizer
{
    public string Normalize(string ingredient)
    {
        ArgumentNullException.ThrowIfNull(ingredient);

        var normalized = ingredient.Trim().ToLowerInvariant();
        if (normalized.Length < 3)
        {
            return normalized;
        }

        if (normalized.EndsWith("ies", StringComparison.Ordinal) && normalized.Length > 4)
        {
            return normalized[..^3] + "y";
        }

        if (normalized.EndsWith("oes", StringComparison.Ordinal)
            || normalized.EndsWith("ches", StringComparison.Ordinal)
            || normalized.EndsWith("shes", StringComparison.Ordinal)
            || normalized.EndsWith("xes", StringComparison.Ordinal)
            || normalized.EndsWith("zes", StringComparison.Ordinal))
        {
            return normalized[..^2];
        }

        if (normalized.EndsWith('s')
            && !normalized.EndsWith("ss", StringComparison.Ordinal)
            && !normalized.EndsWith("us", StringComparison.Ordinal)
            && !normalized.EndsWith("is", StringComparison.Ordinal))
        {
            return normalized[..^1];
        }

        return normalized;
    }
}
