using FridgeRecipe.Application.DTOs;

namespace FridgeRecipe.WebDashboard.Services;

public static class SampleRecipeProvider
{
    private static readonly RecipeMatchDto[] Samples =
    [
        new(
            9001,
            "Spinach & Chickpea Skillet",
            "A bright, creamy one-pan supper that rescues tender greens.",
            "Warm oil and soften onion. Stir in chickpeas and tomatoes.\nFold through spinach until just wilted.\nFinish with yogurt, lemon, and cracked pepper.",
            18,
            2,
            82,
            ["spinach", "chickpeas", "tomato", "onion", "yogurt"],
            ["lemon"],
            8.50m,
            4.25m,
            385,
            21,
            48,
            11,
            []),
        new(
            9002,
            "Tomato Yogurt Toast",
            "Juicy tomatoes and cool yogurt make a quick, satisfying lunch.",
            "Toast bread until golden. Season the yogurt with salt and pepper.\nSpoon yogurt over toast and pile on sliced tomatoes and onion.",
            12,
            2,
            75,
            ["tomato", "onion", "yogurt"],
            ["bread"],
            5.20m,
            2.60m,
            290,
            14,
            36,
            9,
            []),
        new(
            9003,
            "Golden Chickpea Bowl",
            "A pantry-friendly bowl with warm spices and a fresh green finish.",
            "Toast cumin in a pan. Add chickpeas and a splash of water.\nMash a few chickpeas to thicken the sauce, then fold in spinach.",
            16,
            2,
            68,
            ["chickpeas", "spinach", "onion"],
            ["cumin"],
            6.40m,
            3.20m,
            345,
            19,
            52,
            7,
            [])
    ];

    public static IReadOnlyList<RecipeMatchDto> Generate(IReadOnlyCollection<string> availableIngredients)
    {
        var available = availableIngredients
            .Select(Normalize)
            .ToHashSet(StringComparer.Ordinal);
        return Samples.Select(sample =>
        {
            var matched = sample.MatchedIngredients
                .Where(ingredient => available.Contains(Normalize(ingredient)))
                .ToArray();
            var missing = sample.MatchedIngredients
                .Where(ingredient => !available.Contains(Normalize(ingredient)))
                .Concat(sample.MissingIngredients)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var requiredCount = matched.Length + missing.Length;
            var score = requiredCount == 0 ? 0 : decimal.Round(matched.Length * 100m / requiredCount, 2);
            return sample with
            {
                MatchPercentage = score,
                MatchedIngredients = matched,
                MissingIngredients = missing
            };
        })
        .Where(match => match.MatchedIngredients.Count > 0)
        .OrderByDescending(match => match.MatchPercentage)
        .ToArray();
    }

    private static string Normalize(string ingredient) =>
        ingredient.Trim().ToLowerInvariant();
}
