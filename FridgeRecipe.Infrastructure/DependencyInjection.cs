using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Services;
using FridgeRecipe.Infrastructure.AI;
using FridgeRecipe.Infrastructure.Background;
using FridgeRecipe.Infrastructure.Caching;
using FridgeRecipe.Infrastructure.Persistence;
using FridgeRecipe.Infrastructure.Persistence.Repositories;
using FridgeRecipe.Infrastructure.Realtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FridgeRecipe.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFridgeRecipeInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString, postgres => postgres.UseVector());
            }
        });
        services.AddMemoryCache();
        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddSingleton<BackgroundTaskQueue>();
        services.AddSingleton<IBackgroundTaskQueue>(
            serviceProvider => serviceProvider.GetRequiredService<BackgroundTaskQueue>());
        services.AddHostedService<QueuedHostedService>();
        services.AddSignalR();
        services.AddSingleton<IDashboardNotifier, SignalRDashboardNotifier>();

        services.AddScoped<IRecipeRepository, RecipeRepository>();
        services.AddScoped<IIngredientRepository, IngredientRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IRagRecipeService, SemanticKernelRagService>();
        services.AddHttpClient<IFridgeVisionService, GeminiFridgeVisionService>();
        services.AddSingleton<IngredientNormalizer>();
        services.AddSingleton<RecipeMatcher>();
        services.AddSingleton<NutritionAndCostCalculator>();
        return services;
    }
}
