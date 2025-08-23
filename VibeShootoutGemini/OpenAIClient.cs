using System.Net.Http.Json;
using System.Text.Json;

namespace VibeShootoutGemini;

public class OpenAIClient
{
    private readonly HttpClient _http;

    public OpenAIClient(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromMinutes(10);
    }

    public async Task<string> GenerateAsync(string baseUrl, string model, string prompt, string diff, CancellationToken ct)
    {
        var url = baseUrl.TrimEnd('/') + "/v1/chat/completions";
        var content = $"{prompt}\n\n```diff\n{diff}\n```";
        var body = new
        {
            model,
            messages = new object[]
            {
                new { role = "system", content = "You are a senior software engineer doing code review. Provide clear, actionable feedback." },
                new { role = "user", content }
            },
            stream = false,
            temperature = 0.2
        };
        using var resp = await _http.PostAsJsonAsync(url, body, cancellationToken: ct);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.TryGetProperty("choices", out var choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0)
        {
            var first = choices[0];
            if (first.TryGetProperty("message", out var msg) && msg.TryGetProperty("content", out var contentEl))
            {
                return contentEl.GetString() ?? string.Empty;
            }
            if (first.TryGetProperty("text", out var textEl))
            {
                return textEl.GetString() ?? string.Empty;
            }
        }
        return await resp.Content.ReadAsStringAsync(ct);
    }
}
