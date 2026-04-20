using System.Text.Json;
using PulseForge.Clicker.Domain.Interfaces;
using PulseForge.Clicker.Domain.Models;

namespace PulseForge.Clicker.Infrastructure.Persistence;

public sealed class JsonSettingsService : ISettingsService
{
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _root;

    public JsonSettingsService()
    {
        _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PulseForgeClicker");
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(Path.Combine(_root, "profiles"));
        Directory.CreateDirectory(Path.Combine(_root, "patterns"));
        Directory.CreateDirectory(Path.Combine(_root, "logs"));
        Directory.CreateDirectory(Path.Combine(_root, "diagnostics"));
    }

    public string GetAppDataRoot() => _root;
    public string GetLogsPath() => Path.Combine(_root, "logs");

    public async Task<AppSettings> LoadAsync()
    {
        var path = Path.Combine(_root, "settings.json");
        try
        {
            if (!File.Exists(path))
            {
                var defaults = new AppSettings();
                await SaveAsync(defaults);
                return defaults;
            }
            var text = await File.ReadAllTextAsync(path);
            var parsed = JsonSerializer.Deserialize<AppSettings>(text, _json);
            return parsed ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public Task SaveAsync(AppSettings settings)
        => File.WriteAllTextAsync(Path.Combine(_root, "settings.json"), JsonSerializer.Serialize(settings, _json));
}

public sealed class JsonProfileService : IProfileService
{
    private readonly string _folder;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public JsonProfileService(ISettingsService settings)
    {
        _folder = Path.Combine(settings.GetAppDataRoot(), "profiles");
        Directory.CreateDirectory(_folder);
    }

    public async Task<IReadOnlyList<ClickProfile>> GetProfilesAsync()
    {
        var list = new List<ClickProfile>();
        foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
        {
            try
            {
                var text = await File.ReadAllTextAsync(file);
                var p = JsonSerializer.Deserialize<ClickProfile>(text, _json);
                if (p is not null) list.Add(p);
            }
            catch { }
        }

        if (list.Count == 0)
        {
            var seed = new ClickProfile { Name = "Balanced Starter", IsDefault = true };
            await SaveAsync(seed);
            list.Add(seed);
        }

        return list.OrderBy(p => p.Name).ToList();
    }

    public async Task<ClickProfile> SaveAsync(ClickProfile profile)
    {
        profile.UpdatedUtc = DateTimeOffset.UtcNow;
        var path = Path.Combine(_folder, $"{profile.Id:N}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(profile, _json));
        return profile;
    }

    public Task DeleteAsync(Guid profileId)
    {
        var path = Path.Combine(_folder, $"{profileId:N}.json");
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public async Task<ClickProfile> DuplicateAsync(Guid profileId)
    {
        var current = await GetByIdAsync(profileId) ?? throw new InvalidOperationException("Profile not found");
        var clone = JsonSerializer.Deserialize<ClickProfile>(JsonSerializer.Serialize(current, _json), _json)!;
        clone.Id = Guid.NewGuid();
        clone.Name = current.Name + " Copy";
        clone.IsDefault = false;
        clone.CreatedUtc = DateTimeOffset.UtcNow;
        clone.UpdatedUtc = DateTimeOffset.UtcNow;
        return await SaveAsync(clone);
    }

    public async Task<ClickProfile?> GetByIdAsync(Guid profileId)
    {
        var path = Path.Combine(_folder, $"{profileId:N}.json");
        if (!File.Exists(path)) return null;
        var text = await File.ReadAllTextAsync(path);
        return JsonSerializer.Deserialize<ClickProfile>(text, _json);
    }

    public async Task ExportAsync(Guid profileId, string filePath)
    {
        var profile = await GetByIdAsync(profileId) ?? throw new InvalidOperationException("Profile missing");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(profile, _json));
    }

    public async Task<ClickProfile> ImportAsync(string filePath)
    {
        var text = await File.ReadAllTextAsync(filePath);
        var incoming = JsonSerializer.Deserialize<ClickProfile>(text, _json) ?? new ClickProfile();
        incoming.Id = Guid.NewGuid();
        incoming.Name += " Imported";
        return await SaveAsync(incoming);
    }
}

public sealed class JsonPatternService : IPatternService
{
    private readonly string _folder;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public JsonPatternService(ISettingsService settings)
    {
        _folder = Path.Combine(settings.GetAppDataRoot(), "patterns");
        Directory.CreateDirectory(_folder);
    }

    public async Task<IReadOnlyList<PatternDefinition>> GetPatternsAsync()
    {
        var list = new List<PatternDefinition>();
        foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
        {
            try
            {
                var text = await File.ReadAllTextAsync(file);
                var p = JsonSerializer.Deserialize<PatternDefinition>(text, _json);
                if (p is not null) list.Add(p);
            }
            catch { }
        }

        if (list.Count == 0)
        {
            var basePattern = new PatternDefinition { Name = "Adaptive Stream" };
            await SaveAsync(basePattern);
            list.Add(basePattern);
        }

        return list.OrderBy(x => x.Name).ToList();
    }

    public async Task<PatternDefinition> SaveAsync(PatternDefinition pattern)
    {
        pattern.UpdatedUtc = DateTimeOffset.UtcNow;
        await File.WriteAllTextAsync(Path.Combine(_folder, pattern.Id + ".json"), JsonSerializer.Serialize(pattern, _json));
        return pattern;
    }

    public Task DeleteAsync(string id)
    {
        var path = Path.Combine(_folder, id + ".json");
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public async Task<PatternDefinition> DuplicateAsync(string id)
    {
        var existing = (await GetPatternsAsync()).First(x => x.Id == id);
        var clone = JsonSerializer.Deserialize<PatternDefinition>(JsonSerializer.Serialize(existing, _json), _json)!;
        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name = existing.Name + " Copy";
        return await SaveAsync(clone);
    }

    public PatternDefinition Normalize(PatternDefinition pattern, int targetAverageMs)
    {
        var avg = pattern.IntervalsMs.Count == 0 ? targetAverageMs : pattern.IntervalsMs.Average();
        var factor = targetAverageMs / Math.Max(1, avg);
        pattern.IntervalsMs = pattern.IntervalsMs.Select(ms => Math.Max(1, (int)(ms * factor))).ToList();
        return pattern;
    }
}
