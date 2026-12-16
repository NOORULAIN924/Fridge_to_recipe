using System.Net.Http.Headers;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FridgeRecipe.Api.Controllers;

[ApiController]
[Route("api/fridge")]
public sealed class FridgeController(IFridgeVisionService fridgeVisionService) : ControllerBase
{
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> SupportedImageTypes =
        ["image/jpeg", "image/png", "image/webp"];

    [HttpPost("scan-image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImageSizeBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImageSizeBytes + 64 * 1024)]
    [ProducesResponseType(typeof(List<DetectedIngredientDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<List<DetectedIngredientDto>>> ScanImage(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails { Detail = "Select a non-empty image file." });
        }

        if (file.Length > MaxImageSizeBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge,
                new ProblemDetails { Detail = "The image must be 5 MB or smaller." });
        }

        var mimeType = MediaTypeHeaderValue.TryParse(file.ContentType, out var contentType)
            ? contentType.MediaType
            : null;
        if (mimeType is null || !SupportedImageTypes.Contains(mimeType))
        {
            return BadRequest(new ProblemDetails
            {
                Detail = "Supported image types are JPEG, PNG, and WebP."
            });
        }

        await using var imageStream = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await imageStream.CopyToAsync(buffer, cancellationToken);
        var ingredients = await fridgeVisionService.ScanFridgeImageAsync(
            buffer.ToArray(),
            mimeType,
            cancellationToken);
        return Ok(ingredients);
    }
}
