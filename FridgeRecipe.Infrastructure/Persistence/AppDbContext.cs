using FridgeRecipe.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pgvector;

namespace FridgeRecipe.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<SearchHistory> SearchHistories => Set<SearchHistory>();
    public DbSet<FavoriteRecipe> FavoriteRecipes => Set<FavoriteRecipe>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.ToTable("recipes");
            entity.HasKey(recipe => recipe.Id);
            entity.Property(recipe => recipe.Title).HasMaxLength(160).IsRequired();
            entity.Property(recipe => recipe.Description).HasMaxLength(1000).IsRequired();
            entity.Property(recipe => recipe.Instructions).IsRequired();
            entity.Property(recipe => recipe.Embedding)
                .HasConversion(new ValueConverter<float[]?, Vector?>(
                    embedding => embedding == null ? null : new Vector(embedding),
                    vector => vector == null ? null : vector.ToArray()))
                .HasColumnType("vector(768)");
            entity.HasMany(recipe => recipe.RecipeIngredients)
                .WithOne()
                .HasForeignKey(item => item.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasData(RecipeSeedData.Recipes);
        });

        modelBuilder.Entity<Ingredient>(entity =>
        {
            entity.ToTable("ingredients");
            entity.HasKey(ingredient => ingredient.Id);
            entity.Property(ingredient => ingredient.Name).HasMaxLength(100).IsRequired();
            entity.Property(ingredient => ingredient.NormalizedName).HasMaxLength(100).IsRequired();
            entity.Property(ingredient => ingredient.DefaultUnit).HasMaxLength(20).IsRequired();
            entity.Property(ingredient => ingredient.CaloriesPer100g).HasPrecision(10, 2);
            entity.Property(ingredient => ingredient.ProteinPer100g).HasPrecision(10, 2);
            entity.Property(ingredient => ingredient.CarbsPer100g).HasPrecision(10, 2);
            entity.Property(ingredient => ingredient.FatPer100g).HasPrecision(10, 2);
            entity.Property(ingredient => ingredient.PricePerUnitPkr).HasPrecision(10, 4);
            entity.HasIndex(ingredient => ingredient.NormalizedName).IsUnique();
            entity.HasData(RecipeSeedData.Ingredients);
        });

        modelBuilder.Entity<RecipeIngredient>(entity =>
        {
            entity.ToTable("recipe_ingredients");
            entity.HasKey(item => new { item.RecipeId, item.IngredientId });
            entity.Property(item => item.QuantityInGrams).HasPrecision(10, 2);
            entity.Property(item => item.DisplayUnit).HasMaxLength(30).IsRequired();
            entity.HasOne<Ingredient>()
                .WithMany()
                .HasForeignKey(item => item.IngredientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasData(RecipeSeedData.RecipeIngredients);
        });

        modelBuilder.Entity<SearchHistory>(entity =>
        {
            entity.ToTable("search_histories");
            entity.HasKey(history => history.Id);
            entity.Property(history => history.UserId).HasMaxLength(200).IsRequired();
            entity.Property(history => history.EnteredIngredientsJson).IsRequired();
            entity.HasIndex(history => history.SearchedAt);
            entity.HasOne<Recipe>()
                .WithMany()
                .HasForeignKey(history => history.MatchedRecipeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<FavoriteRecipe>(entity =>
        {
            entity.ToTable("favorite_recipes");
            entity.HasKey(favorite => favorite.Id);
            entity.Property(favorite => favorite.UserId).HasMaxLength(200).IsRequired();
            entity.HasIndex(favorite => new { favorite.UserId, favorite.RecipeId }).IsUnique();
            entity.HasOne<Recipe>()
                .WithMany()
                .HasForeignKey(favorite => favorite.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
