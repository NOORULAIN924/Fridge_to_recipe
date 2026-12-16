using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FridgeRecipe.Application.DTOs;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace FridgeRecipe.WebDashboard.Services;

public sealed class ApiClientService(
    IHttpClientFactory httpClientFactory,
    IJSRuntime jsRuntime)
{
    private const string TokenKey = "fridge-recipe.access-token";
    private const string UserKey = "fridge-recipe.current-user";
    private readonly HttpClient _httpClient = httpClientFactory.CreateClient("FridgeRecipeApi");

    public event Action? AuthenticationChanged;

    public Uri ApiBaseAddress => _httpClient.BaseAddress!;

    public async Task<string?> GetAccessTokenAsync() =>
        await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenKey);

    public async Task<string?> GetCurrentUserAsync() =>
        await jsRuntime.InvokeAsync<string?>("localStorage.getItem", UserKey);

    public async Task<DemoLoginResult> DemoLoginAsync(
        string username,
        string role = "User",
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/demo-login")
        {
            Content = JsonContent.Create(new { username, role })
        };
        using var response = await SendAsync(request, cancellationToken, attachToken: false);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response);
        }

        var result = await response.Content.ReadFromJsonAsync<DemoLoginResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidDataException("The API returned an empty demo-login response.");
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenKey, result.AccessToken);
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", UserKey, username);
        AuthenticationChanged?.Invoke();
        return new DemoLoginResult(result.AccessToken, result.ExpiresAt, result.Role);
    }

    public async Task LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        await DemoLoginAsync(email, cancellationToken: cancellationToken);
    }

    public async Task RegisterAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        await DemoLoginAsync(email, cancellationToken: cancellationToken);
    }

    public async Task LogoutAsync()
    {
        await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        await jsRuntime.InvokeVoidAsync("localStorage.removeItem", UserKey);
        AuthenticationChanged?.Invoke();
    }

    public async Task<IReadOnlyList<RecipeMatchDto>> SearchRecipesAsync(
        IReadOnlyList<string> ingredients,
        int maxResults = 20,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/recipes/search")
        {
            Content = JsonContent.Create(new { ingredients, maxResults })
        };
        using var response = await SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response);
        }

        return await response.Content.ReadFromJsonAsync<IReadOnlyList<RecipeMatchDto>>(
                   cancellationToken: cancellationToken)
               ?? [];
    }

    public async Task<List<DetectedIngredientDto>> ScanFridgeImageAsync(
        IBrowserFile file,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        using var content = new MultipartFormDataContent();
        await using var stream = file.OpenReadStream(5 * 1024 * 1024, cancellationToken);
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        content.Add(fileContent, "file", file.Name);

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/fridge/scan-image")
        {
            Content = content
        };
        using var response = await SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response);
        }

        return await response.Content.ReadFromJsonAsync<List<DetectedIngredientDto>>(
                   cancellationToken: cancellationToken)
               ?? [];
    }

    public async Task<DashboardStatsDto?> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/dashboard/stats");
        using var response = await SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response);
        }

        return await response.Content.ReadFromJsonAsync<DashboardStatsDto>(
            cancellationToken: cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        bool attachToken = true)
    {
        if (attachToken)
        {
            var token = await GetAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static async Task<ApiClientException> CreateApiExceptionAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var detail = string.IsNullOrWhiteSpace(body)
            ? response.ReasonPhrase ?? "The API request failed."
            : body;
        return new ApiClientException(response.StatusCode, detail);
    }

    private sealed record DemoLoginResponse(
        string AccessToken,
        string TokenType,
        DateTimeOffset ExpiresAt,
        string Role);
}

public sealed record DemoLoginResult(string AccessToken, DateTimeOffset ExpiresAt, string Role);

public sealed class ApiClientException(HttpStatusCode statusCode, string detail)
    : Exception($"API request failed with {(int)statusCode}: {detail}")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string Detail { get; } = detail;
}
