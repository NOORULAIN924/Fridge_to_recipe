using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace FridgeRecipe.Api.Controllers;

/// <summary>Provides aggregate search and recipe dashboard information.</summary>
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(GetDashboardStatsUseCase getDashboardStatsUseCase) : ControllerBase
{
    /// <summary>Returns dashboard summary cards, top ingredients, popular recipes, and weekly trends.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(DashboardStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardStatsDto>> GetStats(CancellationToken cancellationToken)
    {
        var stats = await getDashboardStatsUseCase.ExecuteAsync(cancellationToken);
        return Ok(stats);
    }
}
