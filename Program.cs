using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text;
using JetScheduleParser;

// Normalize time string to HH:mm
string NormalizeTime(string t) =>
    t
        .Replace('.', ':')
        .Trim()
        .PadLeft(5, '0');

// Parse time range "08:30-10:00" or "08:30 – 10:00" into (start, end)
(string start, string end) ParseTimeRange(string time)
{
    var match = Regex.Match(
        time,
        @"(?<start>\d{1,2}[:\.]\d{2})\s*[-–—]\s*(?<end>\d{1,2}[:\.]\d{2})"
    );

    if (match.Success)
    {
        var start = NormalizeTime(match.Groups["start"].Value);
        var end = NormalizeTime(match.Groups["end"].Value);
        return (start, end);
    }

    var tt = NormalizeTime(time);
    return (tt, tt);
}

// Convert "dd.MM.yyyy" to "yyyy-MM-dd"
string ConvertDate(string date) =>
    DateTime.TryParseExact(date, "dd.MM.yyyy",
        CultureInfo.InvariantCulture, DateTimeStyles.None,
        out var dt) ? dt.ToString("yyyy-MM-dd") : date;

// Config path
var baseDir = AppContext.BaseDirectory;
var configPath = Path.Combine(baseDir, "config.json");

// Load or create config
var config = Config.Load(configPath);
if (config == null)
{
    config = Config.PromptForConfig();
    config.Save(configPath);
    Console.WriteLine($"\n✓ Конфигурация сохранена в {configPath}");
    Console.WriteLine();
}

// Initialize OpenCloud with config URL
var cloud = new OpenCloud(config.OpenCloudUrl);

// Get files
var files = await cloud.GetFilesAsync();
var xlsxFiles = files
    .Where(f => f.Name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
    .ToList();

if (xlsxFiles.Count == 0)
{
    Console.WriteLine("✗ Не найдены .xlsx файлы");
    return;
}

Console.WriteLine($"Найдено файлов: {xlsxFiles.Count}");

// Download and parse all files
var allLessons = new List<Lesson>();
var downloadDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "schedule_download");
Directory.CreateDirectory(downloadDir);

foreach (var xlsxFile in xlsxFiles)
{
    Console.WriteLine($"\nОбработка файла: {xlsxFile.Name}");
    await cloud.DownloadFileAsync(xlsxFile, downloadDir);
    var xlsxPath = Path.Combine(downloadDir, xlsxFile.Name);

    var lessons = ExcelParser.ReadExcel(xlsxPath);
    allLessons.AddRange(lessons);
}

Console.WriteLine($"\nВсего загружено уроков: {allLessons.Count}");

// Filter for configured group
var groupLessons = allLessons
    .Where(l => l.Group == config.Group)
    .ToList();

Console.WriteLine($"Уроков для группы {config.Group}: {groupLessons.Count}");

// Build schedule dictionary: date -> list of lesson objects
var schedule = new Dictionary<string, List<JsonElement>>();

// 1. If schedule.json already exists, load it
var jsonPath = Path.Combine(Environment.CurrentDirectory, "schedule.json");
if (File.Exists(jsonPath))
{
    try
    {
        var existingJson = File.ReadAllText(jsonPath);
        var loaded = JsonSerializer.Deserialize<Dictionary<string, List<JsonElement>>>(existingJson);
        if (loaded != null)
        {
            foreach (var kvp in loaded)
            {
                schedule[kvp.Key] = kvp.Value;
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ⚠ Не удалось прочитать существующий schedule.json: {ex.Message}");
    }
}

// Build newly parsed lessons dictionary
var newSchedule = new Dictionary<string, List<JsonElement>>();
foreach (var lesson in groupLessons)
{
    // Convert date format
    var dateKey = ConvertDate(lesson.Date);

    // Parse time range
    var (start, end) = ParseTimeRange(lesson.Time);

    // Parse number to int
    int num = int.TryParse(lesson.Number, out var n) ? n : 0;

    // Build JSON entry
    var entryJson = JsonSerializer.Serialize(new
    {
        num = num,
        start = start,
        end = end,
        name = lesson.Subject,
        cab = lesson.Classroom
    });

    var entry = JsonSerializer.Deserialize<JsonElement>(entryJson)!;

    if (!newSchedule.ContainsKey(dateKey))
        newSchedule[dateKey] = new List<JsonElement>();

    newSchedule[dateKey].Add(entry);
}

// Sort each new date's lessons by start time, then by number
foreach (var kvp in newSchedule)
{
    kvp.Value.Sort((a, b) =>
    {
        var aNum = a.GetProperty("num").GetInt32();
        var bNum = b.GetProperty("num").GetInt32();
        if (aNum != bNum) return aNum.CompareTo(bNum);
        var aStart = a.GetProperty("start").GetString() ?? "";
        var bStart = b.GetProperty("start").GetString() ?? "";
        return aStart.CompareTo(bStart);
    });
}

// 2. Merge newly parsed lessons into the dictionary (overwriting dates that exist in the new parse)
foreach (var kvp in newSchedule)
{
    schedule[kvp.Key] = kvp.Value;
}

// 3. Remove all entries where the date key (YYYY-MM-DD) is strictly earlier than today (DateTime.Today)
var today = DateTime.Today;
var keysToRemove = new List<string>();
foreach (var key in schedule.Keys)
{
    if (DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateVal))
    {
        if (dateVal.Date < today)
        {
            keysToRemove.Add(key);
        }
    }
}
foreach (var key in keysToRemove)
{
    schedule.Remove(key);
}

// 4. Sort the dictionary by date ascending
var sortedSchedule = schedule
    .OrderBy(kvp => kvp.Key)
    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

// Write schedule.json
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var jsonOutput = JsonSerializer.Serialize(sortedSchedule, jsonOptions);

File.WriteAllText(jsonPath, jsonOutput);

Console.WriteLine($"\n✓ График сохранен в {jsonPath}");
Console.WriteLine();

// Print summary
Console.WriteLine($"Расписание группы {config.Group}:");
foreach (var kvp in sortedSchedule)
{
    Console.WriteLine($"  {kvp.Key}: {kvp.Value.Count} занятий");
    foreach (var lesson in kvp.Value)
    {
        var num = lesson.GetProperty("num").GetInt32();
        var start = lesson.GetProperty("start").GetString() ?? "";
        var end = lesson.GetProperty("end").GetString() ?? "";
        var name = lesson.GetProperty("name").GetString() ?? "";
        var cab = lesson.GetProperty("cab").GetString() ?? "";
        Console.WriteLine($"    {num}: {start}-{end} {name} ({cab})");
    }
}

// Upload to GitHub Gist
Console.WriteLine("\nЗагрузка расписания в GitHub Gist...");
using var httpClient = new HttpClient();
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ScheduleParser");
httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", config.GitHubToken);
httpClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

var gistPayload = new
{
    files = new Dictionary<string, object>
    {
        {
            "Shedule.json",
            new { content = jsonOutput }
        }
    }
};

var gistJson = JsonSerializer.Serialize(gistPayload);
var content = new StringContent(gistJson, Encoding.UTF8, "application/json");

var gistUrl = $"https://api.github.com/gists/{config.GistId}";
var response = await httpClient.PatchAsync(gistUrl, content);

if (response.IsSuccessStatusCode)
{
    Console.WriteLine("✓ Успешно загружено в GitHub Gist!");
}
else
{
    var errorContent = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"✗ Ошибка загрузки в Gist: {(int)response.StatusCode} {response.ReasonPhrase}");
    Console.WriteLine(errorContent);
}