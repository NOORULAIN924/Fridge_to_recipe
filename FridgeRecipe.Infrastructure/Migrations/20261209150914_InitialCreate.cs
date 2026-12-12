using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FridgeRecipe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "ingredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CaloriesPer100g = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ProteinPer100g = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    CarbsPer100g = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    FatPer100g = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PricePerUnitPkr = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    DefaultUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ingredients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "recipes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Instructions = table.Column<string>(type: "text", nullable: false),
                    PrepMinutes = table.Column<int>(type: "integer", nullable: false),
                    Servings = table.Column<int>(type: "integer", nullable: false),
                    Embedding = table.Column<Vector>(type: "vector(768)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "favorite_recipes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecipeId = table.Column<int>(type: "integer", nullable: false),
                    SavedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_favorite_recipes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_favorite_recipes_recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipe_ingredients",
                columns: table => new
                {
                    RecipeId = table.Column<int>(type: "integer", nullable: false),
                    IngredientId = table.Column<int>(type: "integer", nullable: false),
                    QuantityInGrams = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    DisplayUnit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsOptional = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipe_ingredients", x => new { x.RecipeId, x.IngredientId });
                    table.ForeignKey(
                        name: "FK_recipe_ingredients_ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recipe_ingredients_recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "search_histories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EnteredIngredientsJson = table.Column<string>(type: "text", nullable: false),
                    MatchedRecipeId = table.Column<int>(type: "integer", nullable: true),
                    SearchedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_search_histories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_search_histories_recipes_MatchedRecipeId",
                        column: x => x.MatchedRecipeId,
                        principalTable: "recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "ingredients",
                columns: new[] { "Id", "CaloriesPer100g", "CarbsPer100g", "DefaultUnit", "FatPer100g", "Name", "NormalizedName", "PricePerUnitPkr", "ProteinPer100g" },
                values: new object[,]
                {
                    { 1, 77m, 17.5m, "g", 0.1m, "Potato", "potato", 0.08m, 2.0m },
                    { 2, 143m, 0.7m, "g", 9.5m, "Egg", "egg", 0.28m, 12.6m },
                    { 3, 40m, 9.3m, "g", 0.1m, "Onion", "onion", 0.12m, 1.1m },
                    { 4, 18m, 3.9m, "g", 0.2m, "Tomato", "tomato", 0.15m, 0.9m },
                    { 5, 884m, 0m, "g", 100m, "Cooking oil", "cooking oil", 0.62m, 0m },
                    { 6, 40m, 9m, "g", 0.2m, "Green chili", "green chili", 0.35m, 2m },
                    { 7, 364m, 76.3m, "g", 1m, "Wheat flour", "wheat flour", 0.16m, 10.3m },
                    { 8, 360m, 79.3m, "g", 0.7m, "Rice", "rice", 0.30m, 7.1m },
                    { 9, 81m, 14.5m, "g", 0.4m, "Green peas", "green peas", 0.50m, 5.4m },
                    { 10, 80m, 17.8m, "g", 0.8m, "Ginger", "ginger", 0.45m, 1.8m },
                    { 11, 149m, 33.1m, "g", 0.5m, "Garlic", "garlic", 0.38m, 6.4m },
                    { 12, 23m, 3.7m, "g", 0.5m, "Fresh coriander", "fresh coriander", 0.50m, 2.1m },
                    { 13, 375m, 44.2m, "g", 22.3m, "Cumin", "cumin", 1.20m, 17.8m },
                    { 14, 312m, 67.1m, "g", 3.3m, "Turmeric", "turmeric", 1.10m, 9.7m },
                    { 15, 395m, 72m, "g", 5.3m, "Bread crumbs", "bread crumb", 0.35m, 13.4m },
                    { 16, 61m, 4.7m, "g", 3.3m, "Yogurt", "yogurt", 0.22m, 3.5m }
                });

            migrationBuilder.InsertData(
                table: "recipes",
                columns: new[] { "Id", "Description", "Embedding", "Instructions", "PrepMinutes", "Servings", "Title" },
                values: new object[,]
                {
                    { 1, "A quick Pakistani-style potato and egg scramble.", null, "1. Boil and cube the potato. 2. Soften onion and chili in oil, then add tomato and spices. 3. Add potato and beaten eggs; scramble until the eggs are fully cooked. 4. Finish with fresh coriander.", 25, 2, "Aloo Anda Bhurji" },
                    { 2, "A fluffy omelette with onion, tomato, chili, and coriander.", null, "1. Beat the eggs with salt and turmeric. 2. Stir in chopped onion, tomato, chili, and coriander. 3. Cook in a lightly oiled pan over medium heat, turning once, until set.", 15, 2, "Masala Omelette" },
                    { 3, "Whole-wheat flatbread stuffed with spiced potato.", null, "1. Mash boiled potato with onion, chili, cumin, turmeric, and salt. 2. Knead flour with water into a soft dough and rest briefly. 3. Fill and roll each portion carefully. 4. Cook on a hot griddle with a little oil until golden on both sides. 5. Serve with optional yogurt.", 40, 3, "Aloo Paratha" },
                    { 4, "Home-style egg fried rice with peas and aromatics.", null, "1. Cook the rice and allow it to cool so the grains stay separate. 2. Scramble the eggs in a hot pan and set aside. 3. Fry onion, garlic, and ginger in a little oil. 4. Add peas and rice; toss until hot. 5. Return the egg to the pan, season, and serve.", 30, 3, "Egg Fried Rice" },
                    { 5, "A comforting, tangy tomato curry with boiled eggs.", null, "1. Boil and peel the eggs. 2. Cook onion in oil until soft; add ginger, garlic, chili, and spices. 3. Add chopped tomato and simmer into a thick masala. 4. Add eggs and a splash of water; simmer gently for 8 minutes. 5. Garnish with coriander.", 35, 3, "Tomato Egg Curry" },
                    { 6, "Crisp, shallow-fried potato patties with a light egg and crumb coating.", null, "1. Mash boiled potato with onion, chili, cumin, turmeric, and salt. 2. Shape into small patties. 3. Dip in beaten egg, then coat with bread crumbs. 4. Shallow-fry until crisp and golden on both sides; drain and serve hot.", 35, 4, "Potato Cutlets" }
                });

            migrationBuilder.InsertData(
                table: "recipe_ingredients",
                columns: new[] { "IngredientId", "RecipeId", "DisplayUnit", "IsOptional", "QuantityInGrams" },
                values: new object[,]
                {
                    { 1, 1, "g", false, 180m },
                    { 2, 1, "g", false, 100m },
                    { 3, 1, "g", false, 40m },
                    { 4, 1, "g", false, 50m },
                    { 5, 1, "g", false, 10m },
                    { 6, 1, "g", false, 5m },
                    { 12, 1, "g", true, 4m },
                    { 13, 1, "g", false, 1m },
                    { 14, 1, "g", false, 1m },
                    { 2, 2, "g", false, 150m },
                    { 3, 2, "g", false, 30m },
                    { 4, 2, "g", false, 30m },
                    { 5, 2, "g", false, 8m },
                    { 6, 2, "g", false, 5m },
                    { 12, 2, "g", true, 5m },
                    { 14, 2, "g", false, 1m },
                    { 1, 3, "g", false, 150m },
                    { 3, 3, "g", false, 20m },
                    { 5, 3, "g", false, 12m },
                    { 6, 3, "g", false, 4m },
                    { 7, 3, "g", false, 120m },
                    { 13, 3, "g", false, 2m },
                    { 14, 3, "g", false, 1m },
                    { 16, 3, "g", true, 25m },
                    { 2, 4, "g", false, 100m },
                    { 3, 4, "g", false, 30m },
                    { 5, 4, "g", false, 10m },
                    { 8, 4, "g", false, 100m },
                    { 9, 4, "g", false, 60m },
                    { 10, 4, "g", false, 5m },
                    { 11, 4, "g", false, 5m },
                    { 2, 5, "g", false, 150m },
                    { 3, 5, "g", false, 50m },
                    { 4, 5, "g", false, 200m },
                    { 5, 5, "g", false, 12m },
                    { 6, 5, "g", false, 5m },
                    { 10, 5, "g", false, 5m },
                    { 11, 5, "g", false, 5m },
                    { 12, 5, "g", true, 5m },
                    { 13, 5, "g", false, 2m },
                    { 14, 5, "g", false, 1m },
                    { 1, 6, "g", false, 200m },
                    { 2, 6, "g", false, 50m },
                    { 3, 6, "g", false, 20m },
                    { 5, 6, "g", false, 15m },
                    { 6, 6, "g", false, 4m },
                    { 13, 6, "g", false, 2m },
                    { 14, 6, "g", false, 1m },
                    { 15, 6, "g", false, 30m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_favorite_recipes_RecipeId",
                table: "favorite_recipes",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_favorite_recipes_UserId_RecipeId",
                table: "favorite_recipes",
                columns: new[] { "UserId", "RecipeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ingredients_NormalizedName",
                table: "ingredients",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recipe_ingredients_IngredientId",
                table: "recipe_ingredients",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_search_histories_MatchedRecipeId",
                table: "search_histories",
                column: "MatchedRecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_search_histories_SearchedAt",
                table: "search_histories",
                column: "SearchedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "favorite_recipes");

            migrationBuilder.DropTable(
                name: "recipe_ingredients");

            migrationBuilder.DropTable(
                name: "search_histories");

            migrationBuilder.DropTable(
                name: "ingredients");

            migrationBuilder.DropTable(
                name: "recipes");
        }
    }
}
