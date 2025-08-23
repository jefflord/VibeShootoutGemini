using System.Text.Json;

namespace VibeShootoutGemini;

public class AppConfig
{
    public string Provider { get; set; } = "ollama"; // "ollama" or "openai"
    public string OllamaUrl { get; set; } = "http://10.0.0.90:11434";
    public string OpenAIUrl { get; set; } = "http://10.0.0.90:1234";
    public string CodeReviewPrompt { get; set; } = "Below is a git diff, please create a code review using this information";
    public string? RepoPath { get; set; }
    public string LLMModel { get; set; } = "gpt-oss:20b";

    public static string ConfigDirectory
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VibeShootoutGemini");

    public static string ConfigPath => Path.Combine(ConfigDirectory, "appconfig.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return cfg ?? new AppConfig();
            }
        }
        catch { /* ignore, fall back to defaults */ }
        return new AppConfig();
    }

    public static AppConfig Load(CancellationToken _)
    {
        return Load();
    }

    public void Save()
    {
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }
}
