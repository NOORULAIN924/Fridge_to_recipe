using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Domain.Services;

public sealed record AllergyFlags(bool Eggs, bool Dairy, bool Nuts, bool Gluten);

public sealed record NutritionAndCostResult(
    decimal EstimatedTotalCostPkr,
    decimal EstimatedCostPerServingPkr,
    decimal CaloriesPerServing,
    decimal ProteinGramsPerServing,
    decimal CarbsGramsPerServing,
    decimal FatGramsPerServing,
    AllergyFlags AllergyFlags,
    IReadOnlyList<string> AllergyWarnings);

public sealed class NutritionAndCostCalculator
{
    private static readonly string[] EggIngredients = ["egg", "mayonnaise"];
    private static readonly string[] DairyIngredients = ["milk", "cheese", "yogurt", "butter", "cream", "ghee", "whey"];
    private static readonly string[] NutIngredients = ["nut", "peanut", "almond", "cashew", "walnut", "pistachio", "hazelnut"];
    private static readonly string[] GlutenIngredients = ["wheat", "barley", "rye", "flour", "bread", "pasta", "semolina"];

    public NutritionAndCostResult Calculate(
        Recipe recipe,
        IReadOnlyDictionary<int, Ingredient> ingredients)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(ingredients);

        if (recipe.Servings <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipe), "Recipe servings must be greater than zero.");
        }

        decimal totalCost = 0;
        decimal totalCalories = 0;
        decimal totalProtein = 0;
        decimal totalCarbs = 0;
        decimal totalFat = 0;
        var flags = new AllergyFlags(false, false, false, false);

        foreach (var recipeIngredient in recipe.RecipeIngredients)
        {
            if (recipeIngredient.QuantityInGrams < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recipe), "Ingredient quantities cannot be negative.");
            }

            if (!ingredients.TryGetValue(recipeIngredient.IngredientId, out var ingredient))
            {
                throw new InvalidOperationException(
                    $"Ingredient {recipeIngredient.IngredientId} was not provided to the calculator.");
            }

            var quantityRatio = recipeIngredient.QuantityInGrams / 100m;
            totalCalories += ingredient.CaloriesPer100g * quantityRatio;
            totalProtein += ingredient.ProteinPer100g * quantityRatio;
            totalCarbs += ingredient.CarbsPer100g * quantityRatio;
            totalFat += ingredient.FatPer100g * quantityRatio;
            totalCost += CalculateIngredientCost(recipeIngredient.QuantityInGrams, ingredient);
            flags = Merge(flags, GetFlags(ingredient.NormalizedName));
        }

        var warnings = new List<string>(4);
        if (flags.Eggs) warnings.Add("May contain eggs.");
        if (flags.Dairy) warnings.Add("May contain dairy.");
        if (flags.Nuts) warnings.Add("May contain nuts.");
        if (flags.Gluten) warnings.Add("May contain gluten.");

        return new NutritionAndCostResult(
            decimal.Round(totalCost, 2),
            decimal.Round(totalCost / recipe.Servings, 2),
            decimal.Round(totalCalories / recipe.Servings, 2),
            decimal.Round(totalProtein / recipe.Servings, 2),
            decimal.Round(totalCarbs / recipe.Servings, 2),
            decimal.Round(totalFat / recipe.Servings, 2),
            flags,
            warnings);
    }

    private static decimal CalculateIngredientCost(decimal quantityInGrams, Ingredient ingredient)
    {
        var unit = ingredient.DefaultUnit.Trim().ToLowerInvariant();
        // The quantity is stored in grams, so only mass-denominated prices can be estimated directly.
        var unitsRequired = unit switch
        {
            "g" or "gram" or "grams" => quantityInGrams,
            "kg" or "kilogram" or "kilograms" => quantityInGrams / 1000m,
            _ => throw new NotSupportedException(
                $"Cost estimation does not support the ingredient unit '{ingredient.DefaultUnit}'. Use grams or kilograms.")
        };

        return unitsRequired * ingredient.PricePerUnitPkr;
    }

    private static AllergyFlags GetFlags(string normalizedName) => new(
        ContainsAny(normalizedName, EggIngredients),
        ContainsAny(normalizedName, DairyIngredients),
        ContainsAny(normalizedName, NutIngredients),
        ContainsAny(normalizedName, GlutenIngredients));

    private static bool ContainsAny(string name, IEnumerable<string> terms) =>
        terms.Any(term => name.Contains(term, StringComparison.Ordinal));

    private static AllergyFlags Merge(AllergyFlags left, AllergyFlags right) => new(
        left.Eggs || right.Eggs,
        left.Dairy || right.Dairy,
        left.Nuts || right.Nuts,
        left.Gluten || right.Gluten);
}
