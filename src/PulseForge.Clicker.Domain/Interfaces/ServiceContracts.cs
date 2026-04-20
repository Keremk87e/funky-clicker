using PulseForge.Clicker.Domain.Models;
using PulseForge.Clicker.Domain.Enums;

namespace PulseForge.Clicker.Domain.Interfaces;

public interface IClickEngine
{
    EngineStatus Status { get; }
    EngineStatistics Statistics { get; }
    event EventHandler<EngineStatistics>? StatsChanged;
    event EventHandler<EngineStatus>? StatusChanged;
    Task StartAsync(ClickProfile profile, CancellationToken token);
    Task StopAsync();
    Task PauseAsync();
    Task ResumeAsync();
}

public interface IProfileService
{
    Task<IReadOnlyList<ClickProfile>> GetProfilesAsync();
    Task<ClickProfile> SaveAsync(ClickProfile profile);
    Task DeleteAsync(Guid profileId);
    Task<ClickProfile> DuplicateAsync(Guid profileId);
    Task<ClickProfile?> GetByIdAsync(Guid profileId);
    Task ExportAsync(Guid profileId, string filePath);
    Task<ClickProfile> ImportAsync(string filePath);
}

public interface IPatternService
{
    Task<IReadOnlyList<PatternDefinition>> GetPatternsAsync();
    Task<PatternDefinition> SaveAsync(PatternDefinition pattern);
    Task DeleteAsync(string id);
    Task<PatternDefinition> DuplicateAsync(string id);
    PatternDefinition Normalize(PatternDefinition pattern, int targetAverageMs);
}

public interface ISettingsService
{
    Task<AppSettings> LoadAsync();
    Task SaveAsync(AppSettings settings);
    string GetAppDataRoot();
    string GetLogsPath();
}

public interface IHotkeyService
{
    bool TryRegister(string actionName, string hotkey);
    void UnregisterAll();
    event EventHandler<string>? HotkeyTriggered;
    IReadOnlyDictionary<string, string> CurrentBindings { get; }
}

public interface IAudioService
{
    Task PlayAsync(AudioConfiguration config, CancellationToken token);
}

public interface IValidationService
{
    IReadOnlyList<string> ValidateProfile(ClickProfile profile);
}
