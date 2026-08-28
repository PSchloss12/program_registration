using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProgramRegistration.Backend.Application.Auth;

namespace ProgramRegistration.Backend.Infrastructure.Auth;

public sealed class SupabaseSessionLandingPathService(HttpClient httpClient, IConfiguration configuration) : ISessionLandingPathService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<string?> ResolveAsync(string bearerToken, CancellationToken cancellationToken = default)
    {
        var configError = GetSupabaseConfigurationError();
        if (configError is not null)
        {
            return null;
        }

        var currentUserId = await GetCurrentUserIdAsync(bearerToken, cancellationToken);
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return null;
        }

        var profile = await GetSingleAsync<ProfileRow>(bearerToken, $"profiles?select=role&id=eq.{Uri.EscapeDataString(currentUserId)}&limit=1", cancellationToken);
        var role = profile?.Role;

        return role is "platform_admin" or "org_admin" or "org_staff"
            ? "/staff/dashboard"
            : "/onboarding";
    }

    private string? GetSupabaseConfigurationError()
    {
        var url = configuration["Supabase:Url"];
        var anonKey = configuration["Supabase:AnonKey"];

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(anonKey))
        {
            return "Supabase configuration is missing from the backend settings.";
        }

        return null;
    }

    private async Task<string?> GetCurrentUserIdAsync(string bearerToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildSupabaseUri("auth/v1/user"));
        AddHeaders(request, bearerToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<SupabaseUserResponse>(stream, JsonOptions, cancellationToken);
        return payload?.Id;
    }

    private async Task<T?> GetSingleAsync<T>(string bearerToken, string pathAndQuery, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildSupabaseUri($"rest/v1/{pathAndQuery}"));
        AddHeaders(request, bearerToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return default;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var rows = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, cancellationToken);
        return rows is { Count: > 0 } ? rows[0] : default;
    }

    private Uri BuildSupabaseUri(string relativePath)
    {
        var baseUrl = configuration["Supabase:Url"]?.TrimEnd('/');
        return new Uri($"{baseUrl}/{relativePath}", UriKind.Absolute);
    }

    private void AddHeaders(HttpRequestMessage request, string bearerToken)
    {
        var anonKey = configuration["Supabase:AnonKey"] ?? string.Empty;
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        request.Headers.TryAddWithoutValidation("apikey", anonKey);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
    }

    private sealed record SupabaseUserResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;
    }

    private sealed record ProfileRow
    {
        [JsonPropertyName("role")]
        public string? Role { get; init; }
    }
}