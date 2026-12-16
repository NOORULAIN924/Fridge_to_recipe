using FridgeRecipe.Application.DTOs;

namespace FridgeRecipe.Application.Interfaces;

public interface IFridgeVisionService
{
    Task<List<DetectedIngredientDto>> ScanFridgeImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken ct = default);
}
