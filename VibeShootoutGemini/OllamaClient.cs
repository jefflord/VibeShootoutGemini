using System.Net.Http.Json;
using System.Text.Json;

namespace VibeShootoutGemini;

public class OllamaClient
{
    private readonly HttpClient _http;

    public OllamaClient(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromMinutes(10);
    }

    public async Task<string> GenerateAsync(string baseUrl, string model, string prompt, string diff, CancellationToken ct)
    {
        var url = baseUrl.TrimEnd('/') + "/api/generate";
        var body = new
        {
            model,
            prompt = $"{prompt}\n\n```diff\n{diff}\n```",
            stream = false
        };
        using var resp = await _http.PostAsJsonAsync(url, body, cancellationToken: ct);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.TryGetProperty("response", out var response))
        {
            return response.GetString() ?? string.Empty;
        }
        return await resp.Content.ReadAsStringAsync(ct);
    }
}
