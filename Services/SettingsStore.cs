using System.IO;
using System.Text.Json;

namespace LeagueHelpoWithDotnet.Services;

public class ExtraTab
{
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
}

public class AppSettings
{
    public string Username { get; set; } = "";
    public string Tag { get; set; } = "";
    public string Region { get; set; } = "EUW";
    public List<ExtraTab> ExtraTabs { get; set; } = [];
    public string Notes { get; set; } = "";
    public bool AdblockEnabled { get; set; } = true;
}

public class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _folder;
    private readonly string _path;

    public AppSettings Current { get; private set; }

    public SettingsStore(string? folder = null)
    {
        _folder = folder ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "League-Helpo");
        _path = Path.Combine(_folder, "settings.json");
        Current = Load();
    }

    public void Save()
    {
        Directory.CreateDirectory(_folder);

        // Write to a temp file first, so a crash can't leave a half-written file.
        string temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Current, JsonOptions));
        File.Move(temp, _path, overwrite: true);
    }

    private AppSettings Load()
    {
        if (File.Exists(_path))
        {
            var saved = Read(_path);
            if (saved != null) return saved;

            // Unreadable: keep a copy instead of overwriting it later.
            File.Move(_path, _path + ".bak", overwrite: true);
            return new AppSettings();
        }

        // First start: import the Electron settings once. The old file stays as it is.
        string oldPath = Path.Combine(_folder, "config.json");
        var imported = File.Exists(oldPath) ? Read(oldPath) : null;
        if (imported == null) return new AppSettings();

        Current = imported;
        Save();
        return imported;
    }

    private static AppSettings? Read(string path)
    {
        try
        {
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
            if (s == null) return null;

            // JSON null would otherwise replace the defaults.
            s.Username ??= "";
            s.Tag ??= "";
            s.Region = string.IsNullOrEmpty(s.Region) ? "EUW" : s.Region;
            s.Notes ??= "";
            s.ExtraTabs ??= [];
            s.ExtraTabs.RemoveAll(t => t == null);
            foreach (var t in s.ExtraTabs)
            {
                t.Label ??= "";
                t.Url ??= "";
            }
            return s;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
