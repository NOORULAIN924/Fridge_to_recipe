using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FridgeRecipe.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace FridgeRecipe.Api.Controllers;

/// <summary>Issues development-only demo authentication tokens.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IConfiguration configuration, IWebHostEnvironment environment) : ControllerBase
{
    /// <summary>Creates a demo JWT for a User or Admin without an external identity provider.</summary>
    [HttpPost("demo-login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DemoLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult<DemoLoginResponse> DemoLogin(
        [FromBody] DemoLoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var role = request.Role.Trim();
        if (!role.Equals("User", StringComparison.OrdinalIgnoreCase)
            && !role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(request.Role), "Role must be User or Admin.");
            return ValidationProblem(ModelState);
        }

        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Demo authentication is not configured.",
                detail: "Set Jwt:Secret to a random value of at least 32 bytes in development settings.");
        }

        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var canonicalRole = role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "User";
        var subject = $"demo:{request.Username.Trim().ToLowerInvariant()}";
        var expiresAt = DateTimeOffset.UtcNow.AddHours(8);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject),
            new Claim(JwtRegisteredClaimNames.Name, request.Username.Trim()),
            new Claim("role", canonicalRole)
        };
        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: string.IsNullOrWhiteSpace(issuer) ? null : issuer,
            audience: string.IsNullOrWhiteSpace(audience) ? null : audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: signingCredentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return Ok(new DemoLoginResponse(accessToken, "Bearer", expiresAt, canonicalRole));
    }
}
