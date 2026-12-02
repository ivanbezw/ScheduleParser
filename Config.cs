using System.Text.Json;

namespace JetScheduleParser;

public class Config
{
    public string OpenCloudUrl { get; set; } = "";
    public string GitHubToken { get; set; } = "";
    public string GistId { get; set; } = "";
    public string Group { get; set; } = "";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static Config? Load(string configPath)
    {
        if (!File.Exists(configPath))
            return null;

        try
        {
            var json = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<Config>(json);
            return config ?? new Config();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Ошибка чтения config.json: {ex.Message}");
            return new Config();
        }
    }

    public void Save(string configPath)
    {
        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(configPath, json);
    }

    public static Config PromptForConfig()
    {
        var config = new Config();

        Console.WriteLine("=== Первичная настройка ===");
        Console.WriteLine();

        // OpenCloud URL
        while (string.IsNullOrWhiteSpace(config.OpenCloudUrl))
        {
            Console.Write("OpenCloud WebDAV URL: ");
            config.OpenCloudUrl = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(config.OpenCloudUrl))
                Console.WriteLine("  URL не может быть пустым");
        }

        // Group
        while (string.IsNullOrWhiteSpace(config.Group))
        {
            Console.Write("Номер группы (например, 210): ");
            config.Group = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(config.Group))
                Console.WriteLine("  Номер группы не может быть пустым");
        }

        // GitHub Token
        while (string.IsNullOrWhiteSpace(config.GitHubToken))
        {
            Console.Write("GitHub Personal Access Token: ");
            config.GitHubToken = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(config.GitHubToken))
                Console.WriteLine("  Токен не может быть пустым");
        }

        // Gist ID (can be full URL or just ID)
        while (string.IsNullOrWhiteSpace(config.GistId))
        {
            Console.Write("GitHub Gist ID или полный URL: ");
            var input = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(input))
            {
                Console.WriteLine("  Gist ID не может быть пустым");
                continue;
            }

            // Extract ID from full URL if provided
            config.GistId = ExtractGistId(input);
        }

        return config;
    }

    private static string ExtractGistId(string input)
    {
        // If it's a full URL like https://gist.github.com/username/abc123 or https://api.github.com/gists/abc123
        var match = System.Text.RegularExpressions.Regex.Match(input, @"([a-f0-9]{32})");
        if (match.Success)
            return match.Value;

        // Assume it's already just the ID
        return input;
    }
}