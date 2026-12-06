using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Infrastructure.Persistence;

internal static class RecipeSeedData
{
    public static readonly Ingredient[] Ingredients =
    [
        new() { Id = 1, Name = "Potato", NormalizedName = "potato", CaloriesPer100g = 77, ProteinPer100g = 2.0m, CarbsPer100g = 17.5m, FatPer100g = 0.1m, PricePerUnitPkr = 0.08m },
        new() { Id = 2, Name = "Egg", NormalizedName = "egg", CaloriesPer100g = 143, ProteinPer100g = 12.6m, CarbsPer100g = 0.7m, FatPer100g = 9.5m, PricePerUnitPkr = 0.28m },
        new() { Id = 3, Name = "Onion", NormalizedName = "onion", CaloriesPer100g = 40, ProteinPer100g = 1.1m, CarbsPer100g = 9.3m, FatPer100g = 0.1m, PricePerUnitPkr = 0.12m },
        new() { Id = 4, Name = "Tomato", NormalizedName = "tomato", CaloriesPer100g = 18, ProteinPer100g = 0.9m, CarbsPer100g = 3.9m, FatPer100g = 0.2m, PricePerUnitPkr = 0.15m },
        new() { Id = 5, Name = "Cooking oil", NormalizedName = "cooking oil", CaloriesPer100g = 884, ProteinPer100g = 0, CarbsPer100g = 0, FatPer100g = 100, PricePerUnitPkr = 0.62m },
        new() { Id = 6, Name = "Green chili", NormalizedName = "green chili", CaloriesPer100g = 40, ProteinPer100g = 2, CarbsPer100g = 9, FatPer100g = 0.2m, PricePerUnitPkr = 0.35m },
        new() { Id = 7, Name = "Wheat flour", NormalizedName = "wheat flour", CaloriesPer100g = 364, ProteinPer100g = 10.3m, CarbsPer100g = 76.3m, FatPer100g = 1m, PricePerUnitPkr = 0.16m },
        new() { Id = 8, Name = "Rice", NormalizedName = "rice", CaloriesPer100g = 360, ProteinPer100g = 7.1m, CarbsPer100g = 79.3m, FatPer100g = 0.7m, PricePerUnitPkr = 0.30m },
        new() { Id = 9, Name = "Green peas", NormalizedName = "green peas", CaloriesPer100g = 81, ProteinPer100g = 5.4m, CarbsPer100g = 14.5m, FatPer100g = 0.4m, PricePerUnitPkr = 0.50m },
        new() { Id = 10, Name = "Ginger", NormalizedName = "ginger", CaloriesPer100g = 80, ProteinPer100g = 1.8m, CarbsPer100g = 17.8m, FatPer100g = 0.8m, PricePerUnitPkr = 0.45m },
        new() { Id = 11, Name = "Garlic", NormalizedName = "garlic", CaloriesPer100g = 149, ProteinPer100g = 6.4m, CarbsPer100g = 33.1m, FatPer100g = 0.5m, PricePerUnitPkr = 0.38m },
        new() { Id = 12, Name = "Fresh coriander", NormalizedName = "fresh coriander", CaloriesPer100g = 23, ProteinPer100g = 2.1m, CarbsPer100g = 3.7m, FatPer100g = 0.5m, PricePerUnitPkr = 0.50m },
        new() { Id = 13, Name = "Cumin", NormalizedName = "cumin", CaloriesPer100g = 375, ProteinPer100g = 17.8m, CarbsPer100g = 44.2m, FatPer100g = 22.3m, PricePerUnitPkr = 1.20m },
        new() { Id = 14, Name = "Turmeric", NormalizedName = "turmeric", CaloriesPer100g = 312, ProteinPer100g = 9.7m, CarbsPer100g = 67.1m, FatPer100g = 3.3m, PricePerUnitPkr = 1.10m },
        new() { Id = 15, Name = "Bread crumbs", NormalizedName = "bread crumb", CaloriesPer100g = 395, ProteinPer100g = 13.4m, CarbsPer100g = 72m, FatPer100g = 5.3m, PricePerUnitPkr = 0.35m },
        new() { Id = 16, Name = "Yogurt", NormalizedName = "yogurt", CaloriesPer100g = 61, ProteinPer100g = 3.5m, CarbsPer100g = 4.7m, FatPer100g = 3.3m, PricePerUnitPkr = 0.22m }
    ];

    public static readonly Recipe[] Recipes =
    [
        new() { Id = 1, Title = "Aloo Anda Bhurji", Description = "A quick Pakistani-style potato and egg scramble.", Instructions = "1. Boil and cube the potato. 2. Soften onion and chili in oil, then add tomato and spices. 3. Add potato and beaten eggs; scramble until the eggs are fully cooked. 4. Finish with fresh coriander.", PrepMinutes = 25, Servings = 2 },
        new() { Id = 2, Title = "Masala Omelette", Description = "A fluffy omelette with onion, tomato, chili, and coriander.", Instructions = "1. Beat the eggs with salt and turmeric. 2. Stir in chopped onion, tomato, chili, and coriander. 3. Cook in a lightly oiled pan over medium heat, turning once, until set.", PrepMinutes = 15, Servings = 2 },
        new() { Id = 3, Title = "Aloo Paratha", Description = "Whole-wheat flatbread stuffed with spiced potato.", Instructions = "1. Mash boiled potato with onion, chili, cumin, turmeric, and salt. 2. Knead flour with water into a soft dough and rest briefly. 3. Fill and roll each portion carefully. 4. Cook on a hot griddle with a little oil until golden on both sides. 5. Serve with optional yogurt.", PrepMinutes = 40, Servings = 3 },
        new() { Id = 4, Title = "Egg Fried Rice", Description = "Home-style egg fried rice with peas and aromatics.", Instructions = "1. Cook the rice and allow it to cool so the grains stay separate. 2. Scramble the eggs in a hot pan and set aside. 3. Fry onion, garlic, and ginger in a little oil. 4. Add peas and rice; toss until hot. 5. Return the egg to the pan, season, and serve.", PrepMinutes = 30, Servings = 3 },
        new() { Id = 5, Title = "Tomato Egg Curry", Description = "A comforting, tangy tomato curry with boiled eggs.", Instructions = "1. Boil and peel the eggs. 2. Cook onion in oil until soft; add ginger, garlic, chili, and spices. 3. Add chopped tomato and simmer into a thick masala. 4. Add eggs and a splash of water; simmer gently for 8 minutes. 5. Garnish with coriander.", PrepMinutes = 35, Servings = 3 },
        new() { Id = 6, Title = "Potato Cutlets", Description = "Crisp, shallow-fried potato patties with a light egg and crumb coating.", Instructions = "1. Mash boiled potato with onion, chili, cumin, turmeric, and salt. 2. Shape into small patties. 3. Dip in beaten egg, then coat with bread crumbs. 4. Shallow-fry until crisp and golden on both sides; drain and serve hot.", PrepMinutes = 35, Servings = 4 }
    ];

    public static readonly RecipeIngredient[] RecipeIngredients =
    [
        Link(1, 1, 180, "g"), Link(1, 2, 100, "g"), Link(1, 3, 40, "g"), Link(1, 4, 50, "g"), Link(1, 5, 10, "g"), Link(1, 6, 5, "g"), Link(1, 12, 4, "g", true), Link(1, 13, 1, "g"), Link(1, 14, 1, "g"),
        Link(2, 2, 150, "g"), Link(2, 3, 30, "g"), Link(2, 4, 30, "g"), Link(2, 5, 8, "g"), Link(2, 6, 5, "g"), Link(2, 12, 5, "g", true), Link(2, 14, 1, "g"),
        Link(3, 7, 120, "g"), Link(3, 1, 150, "g"), Link(3, 3, 20, "g"), Link(3, 5, 12, "g"), Link(3, 6, 4, "g"), Link(3, 13, 2, "g"), Link(3, 14, 1, "g"), Link(3, 16, 25, "g", true),
        Link(4, 8, 100, "g"), Link(4, 2, 100, "g"), Link(4, 9, 60, "g"), Link(4, 3, 30, "g"), Link(4, 5, 10, "g"), Link(4, 10, 5, "g"), Link(4, 11, 5, "g"),
        Link(5, 2, 150, "g"), Link(5, 4, 200, "g"), Link(5, 3, 50, "g"), Link(5, 5, 12, "g"), Link(5, 6, 5, "g"), Link(5, 10, 5, "g"), Link(5, 11, 5, "g"), Link(5, 13, 2, "g"), Link(5, 14, 1, "g"), Link(5, 12, 5, "g", true),
        Link(6, 1, 200, "g"), Link(6, 2, 50, "g"), Link(6, 15, 30, "g"), Link(6, 3, 20, "g"), Link(6, 5, 15, "g"), Link(6, 6, 4, "g"), Link(6, 13, 2, "g"), Link(6, 14, 1, "g")
    ];

    private static RecipeIngredient Link(
        int recipeId,
        int ingredientId,
        decimal quantityInGrams,
        string displayUnit,
        bool isOptional = false) =>
        new()
        {
            RecipeId = recipeId,
            IngredientId = ingredientId,
            QuantityInGrams = quantityInGrams,
            DisplayUnit = displayUnit,
            IsOptional = isOptional
        };
}
