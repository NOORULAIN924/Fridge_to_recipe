using System.Net.Http.Json;
using System.Text.Json;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FridgeRecipe.Infrastructure.AI;

public sealed class GeminiFridgeVisionService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<GeminiFridgeVisionService> logger) : IFridgeVisionService
{
    private const string DefaultModel = "gemini-2.5-flash";
    private const string Prompt = """
        Identify only visible food ingredients in this fridge photo. Return a strict JSON array and no markdown.
        Each object must contain Name (string), Category (one of Vegetables, Dairy, Meat, Grains, Spices, Other),
        EstimatedQuantity (number), Unit (short string such as pcs, g, kg, or ml),
        SuggestedExpiryDays (non-negative integer), and Confidence (number from 0 to 1).
        Estimate reasonable quantities and expiry days from the visible food. Do not include non-food items.
        """;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string? _apiKey = configuration["Gemini:ApiKey"];
    private readonly string _model = configuration["Gemini:VisionModel"] ?? DefaultModel;

    public async Task<List<DetectedIngredientDto>> ScanFridgeImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(imageBytes);
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);

        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            return CreateDemoIngredients();
        }

        try
        {
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = Prompt },
                            new
                            {
                                inline_data = new
                                {
                                    mime_type = mimeType,
                                    data = Convert.ToBase64String(imageBytes)
                                }
                            }
                        }
                    }
                },
                generationConfig = new { responseMimeType = "application/json" }
            };
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
            using var response = await httpClient.PostAsJsonAsync(endpoint, requestBody, ct);
            response.EnsureSuccessStatusCode();

            using var responseJson = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(ct),
                cancellationToken: ct);
            var text = responseJson.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new JsonException("Gemini returned an empty ingredient scan.");
            }

            return JsonSerializer.Deserialize<List<DetectedIngredientDto>>(text, JsonOptions)
                ?? throw new JsonException("Gemini returned an empty ingredient list.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException
            or JsonException
            or InvalidOperationException
            or TaskCanceledException)
        {
            logger.LogWarning(exception, "Gemini fridge scan failed; returning demo ingredients.");
            return CreateDemoIngredients();
        }
    }

    private static List<DetectedIngredientDto> CreateDemoIngredients() =>
    [
        new("Eggs", "Dairy", 6, "pcs", 18, 0.96),
        new("Tomatoes", "Vegetables", 4, "pcs", 5, 0.93),
        new("Milk", "Dairy", 1, "l", 4, 0.91),
        new("Cheddar Cheese", "Dairy", 200, "g", 14, 0.88),
        new("Spinach", "Vegetables", 150, "g", 3, 0.9)
    ];
}
