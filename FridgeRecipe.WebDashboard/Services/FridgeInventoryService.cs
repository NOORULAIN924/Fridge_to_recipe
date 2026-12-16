using System.Text.Json;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.SharedUI.Models;
using Microsoft.JSInterop;

namespace FridgeRecipe.WebDashboard.Services;

public sealed class FridgeInventoryService(IJSRuntime jsRuntime)
{
    private const string InventoryKey = "fridge-recipe.inventory";
    private const string ActivityKey = "fridge-recipe.activity";
    private const string CommunityKey = "fridge-recipe.community";
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private bool _initialized;

    public IReadOnlyList<FridgeIngredient> Ingredients { get; private set; } = [];
    public IReadOnlyList<FridgeActivity> Activities { get; private set; } = [];
    public IReadOnlyList<CommunityRecipe> CommunityRecipes { get; private set; } = [];
    public event Action? Changed;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        var storedIngredients = await ReadAsync<List<FridgeIngredient>>(InventoryKey);
        Ingredients = storedIngredients ?? CreateDemoInventory();
        Activities = await ReadAsync<List<FridgeActivity>>(ActivityKey) ?? [];
        CommunityRecipes = await ReadAsync<List<CommunityRecipe>>(CommunityKey) ?? CreateCommunitySamples();
        _initialized = true;

        if (storedIngredients is null)
        {
            Activities = CreateInitialActivities(Ingredients);
            await PersistAsync();
        }
        else
        {
            await PersistCommunityAsync();
        }

        Changed?.Invoke();
    }

    public async Task AddAsync(FridgeIngredient ingredient)
    {
        EnsureInitialized();
        Ingredients = Ingredients.Append(ingredient).ToArray();
        Activities = AddActivity(
            FridgeActivityKind.Added,
            $"{ingredient.Name} was added to the fridge.",
            ingredient.Name,
            ingredient.Quantity,
            ingredient.Unit);
        await PersistAsync();
    }

    public async Task AddDetectedAsync(IEnumerable<DetectedIngredientDto> detectedIngredients)
    {
        EnsureInitialized();
        var additions = detectedIngredients
            .Where(item => !string.IsNullOrWhiteSpace(item.Name) && item.EstimatedQuantity > 0)
            .Select(item =>
            {
                var quantity = item.EstimatedQuantity;
                var expiryDays = Math.Max(0, item.SuggestedExpiryDays);
                return new FridgeIngredient(
                    Guid.NewGuid(),
                    item.Name.Trim(),
                    item.Category,
                    quantity,
                    item.Unit,
                    DateTimeOffset.Now.AddDays(expiryDays),
                    0,
                    quantity);
            })
            .ToArray();
        if (additions.Length == 0)
        {
            return;
        }

        Ingredients = Ingredients.Concat(additions).ToArray();
        foreach (var item in additions)
        {
            Activities = AddActivity(
                FridgeActivityKind.Added,
                $"{item.Name} was added to the fridge from a photo scan.",
                item.Name,
                item.Quantity,
                item.Unit);
        }

        await PersistAsync();
    }

    public async Task ConsumeAsync(Guid ingredientId)
    {
        EnsureInitialized();
        var item = Ingredients.FirstOrDefault(candidate => candidate.Id == ingredientId);
        if (item is null)
        {
            return;
        }

        var cost = item.OriginalQuantity <= 0
            ? item.EstimatedCost
            : item.EstimatedCost * item.Quantity / item.OriginalQuantity;
        Ingredients = Ingredients.Where(candidate => candidate.Id != ingredientId).ToArray();
        Activities = AddActivity(
            FridgeActivityKind.Consumed,
            $"{item.Name} was consumed and kept out of the bin.",
            item.Name,
            item.Quantity,
            item.Unit,
            cost);
        await PersistAsync();
    }

    public async Task WasteAsync(Guid ingredientId)
    {
        EnsureInitialized();
        var item = Ingredients.FirstOrDefault(candidate => candidate.Id == ingredientId);
        if (item is null)
        {
            return;
        }

        Ingredients = Ingredients.Where(candidate => candidate.Id != ingredientId).ToArray();
        Activities = AddActivity(
            FridgeActivityKind.Wasted,
            $"{item.Name} was marked as wasted.",
            item.Name,
            item.Quantity,
            item.Unit);
        await PersistAsync();
    }

    public async Task DeleteAsync(Guid ingredientId)
    {
        EnsureInitialized();
        var item = Ingredients.FirstOrDefault(candidate => candidate.Id == ingredientId);
        if (item is null)
        {
            return;
        }

        Ingredients = Ingredients.Where(candidate => candidate.Id != ingredientId).ToArray();
        Activities = AddActivity(
            FridgeActivityKind.Deleted,
            $"{item.Name} was removed from the fridge.",
            item.Name);
        await PersistAsync();
    }

    public async Task<int> CookRecipeAsync(string recipeTitle, IEnumerable<string> matchedIngredients)
    {
        EnsureInitialized();
        var matched = matchedIngredients.Select(Normalize).ToHashSet(StringComparer.Ordinal);
        var consumedItems = Ingredients
            .Where(item => matched.Contains(Normalize(item.Name)))
            .ToArray();

        foreach (var item in consumedItems)
        {
            var cost = item.OriginalQuantity <= 0
                ? item.EstimatedCost
                : item.EstimatedCost * item.Quantity / item.OriginalQuantity;
            Activities = AddActivity(
                FridgeActivityKind.Consumed,
                $"{item.Name} was used in {recipeTitle}.",
                item.Name,
                item.Quantity,
                item.Unit,
                cost);
        }

        var consumedIds = consumedItems.Select(item => item.Id).ToHashSet();
        Ingredients = Ingredients.Where(item => !consumedIds.Contains(item.Id)).ToArray();
        Activities = AddActivity(
            FridgeActivityKind.RecipeCooked,
            $"{recipeTitle} was cooked with {consumedItems.Length} fridge item(s).");
        await PersistAsync();
        return consumedItems.Length;
    }

    public async Task ShareRecipeAsync(CommunityRecipe recipe)
    {
        EnsureInitialized();
        CommunityRecipes = [recipe, .. CommunityRecipes];
        await PersistCommunityAsync();
        Changed?.Invoke();
    }

    private async Task<T?> ReadAsync<T>(string key)
    {
        var json = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", key);
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, _jsonOptions);
    }

    private async Task PersistAsync()
    {
        await WriteAsync(InventoryKey, Ingredients);
        await WriteAsync(ActivityKey, Activities);
        Changed?.Invoke();
    }

    private Task PersistCommunityAsync() => WriteAsync(CommunityKey, CommunityRecipes);

    private async Task WriteAsync<T>(string key, T value)
    {
        var json = JsonSerializer.Serialize(value, _jsonOptions);
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", key, json);
    }

    private IReadOnlyList<FridgeActivity> AddActivity(
        FridgeActivityKind kind,
        string message,
        string? itemName = null,
        decimal quantity = 0,
        string unit = "g",
        decimal estimatedCost = 0) =>
        [
            new FridgeActivity(
                Guid.NewGuid(),
                kind,
                message,
                DateTimeOffset.UtcNow,
                itemName,
                quantity,
                unit,
                estimatedCost),
            .. Activities
        ];

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();

    private void EnsureInitialized()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("Initialize the fridge store before using it.");
        }
    }

    private static IReadOnlyList<FridgeIngredient> CreateDemoInventory()
    {
        var now = DateTimeOffset.Now;
        return
        [
            new(Guid.NewGuid(), "Spinach", "Vegetables", 250, "g", now.AddHours(18), 3.50m, 250),
            new(Guid.NewGuid(), "Greek yogurt", "Dairy", 400, "g", now.AddHours(40), 4.25m, 400),
            new(Guid.NewGuid(), "Tomatoes", "Vegetables", 500, "g", now.AddDays(4), 2.75m, 500),
            new(Guid.NewGuid(), "Chickpeas", "Grains", 1, "kg", now.AddDays(8), 3.80m, 1),
            new(Guid.NewGuid(), "Onion", "Vegetables", 3, "pcs", now.AddDays(6), 1.50m, 3)
        ];
    }

    private static IReadOnlyList<FridgeActivity> CreateInitialActivities(
        IReadOnlyList<FridgeIngredient> ingredients)
    {
        var now = DateTimeOffset.UtcNow;
        return ingredients
            .Select((item, index) => new FridgeActivity(
                Guid.NewGuid(),
                FridgeActivityKind.Added,
                $"{item.Name} was added to your demo fridge.",
                now.AddMinutes(-index * 5),
                item.Name,
                item.Quantity,
                item.Unit))
            .ToArray();
    }

    private static IReadOnlyList<CommunityRecipe> CreateCommunitySamples()
    {
        var now = DateTimeOffset.UtcNow;
        return
        [
            new(
                Guid.NewGuid(),
                "Wilted Greens Frittata",
                "A quick, flexible skillet meal for greens that need using.",
                ["spinach", "eggs", "onion"],
                "Whisk eggs. Fold through chopped greens and onion. Cook gently in a skillet until set.",
                "Maya",
                5,
                now.AddDays(-1)),
            new(
                Guid.NewGuid(),
                "Chickpea Tomato Bowl",
                "Pantry chickpeas meet ripe tomatoes and a bright lemon dressing.",
                ["chickpeas", "tomatoes", "lemon"],
                "Warm chickpeas. Toss tomatoes with lemon and herbs, then spoon over the chickpeas.",
                "Sam",
                4,
                now.AddDays(-3)),
            new(
                Guid.NewGuid(),
                "Yogurt Herb Flatbread",
                "A no-waste way to use the last of a tub of yogurt.",
                ["yogurt", "flour", "herbs"],
                "Mix yogurt with flour and herbs into a dough. Roll thin and cook in a hot dry pan.",
                "Ari",
                5,
                now.AddDays(-5))
        ];
    }
}
