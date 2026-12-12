using FridgeRecipe.WebDashboard.Components;
using FridgeRecipe.WebDashboard.Services;
using FridgeRecipe.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient("FridgeRecipeApi", client =>
{
    var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
    if (string.IsNullOrWhiteSpace(apiBaseUrl))
    {
        apiBaseUrl = builder.Environment.IsDevelopment()
            ? "http://localhost:5150"
            : "https://localhost:7150";
    }

    client.BaseAddress = new Uri(apiBaseUrl, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<ApiClientService>();
builder.Services.AddScoped<FridgeInventoryService>();
builder.Services.AddScoped<DashboardSignalRClient>();
builder.Services.AddSingleton<IngredientNormalizer>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
