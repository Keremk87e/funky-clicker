using System.Collections.ObjectModel;
using Microsoft.Extensions.Logging;
using PulseForge.Clicker.Application.Commands;
using PulseForge.Clicker.Domain.Enums;
using PulseForge.Clicker.Domain.Interfaces;
using PulseForge.Clicker.Domain.Models;

namespace PulseForge.Clicker.Application.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly IClickEngine _engine;
    private readonly IProfileService _profiles;
    private readonly IPatternService _patterns;
    private readonly ISettingsService _settings;
    private readonly IHotkeyService _hotkeys;
    private readonly IValidationService _validation;
    private readonly ILogger<MainViewModel> _logger;
    private CancellationTokenSource? _sessionCts;
    private ClickProfile? _selectedProfile;
    private string _status = "Idle";
    private string _diagnostics = "Ready";

    public ObservableCollection<ClickProfile> Profiles { get; } = new();
    public ObservableCollection<PatternDefinition> Patterns { get; } = new();
    public ObservableCollection<string> LogLines { get; } = new();

    public ClickProfile? SelectedProfile
    {
        get => _selectedProfile;
        set { if (Set(ref _selectedProfile, value)) Raise(nameof(CanEditProfile)); }
    }

    public string Status { get => _status; set => Set(ref _status, value); }
    public string Diagnostics { get => _diagnostics; set => Set(ref _diagnostics, value); }
    public EngineStatistics Statistics => _engine.Statistics;
    public bool CanEditProfile => SelectedProfile is not null && !SelectedProfile.IsReadOnly;

    public RelayCommand NewProfileCommand { get; }
    public RelayCommand DuplicateProfileCommand { get; }
    public AsyncRelayCommand DeleteProfileCommand { get; }
    public AsyncRelayCommand StartCommand { get; }
    public AsyncRelayCommand StopCommand { get; }
    public AsyncRelayCommand PauseCommand { get; }
    public AsyncRelayCommand ResumeCommand { get; }
    public AsyncRelayCommand SaveProfileCommand { get; }
    public AsyncRelayCommand TestSoundCommand { get; }

    public MainViewModel(IClickEngine engine, IProfileService profiles, IPatternService patterns,
        ISettingsService settings, IHotkeyService hotkeys, IValidationService validation,
        ILogger<MainViewModel> logger)
    {
        _engine = engine; _profiles = profiles; _patterns = patterns; _settings = settings;
        _hotkeys = hotkeys; _validation = validation; _logger = logger;

        NewProfileCommand = new RelayCommand(NewProfile);
        DuplicateProfileCommand = new RelayCommand(async () => await DuplicateAsync(), () => SelectedProfile is not null);
        DeleteProfileCommand = new AsyncRelayCommand(DeleteAsync, () => CanEditProfile);
        StartCommand = new AsyncRelayCommand(StartAsync, () => SelectedProfile is not null && _engine.Status is EngineStatus.Idle or EngineStatus.Disabled or EngineStatus.Completed);
        StopCommand = new AsyncRelayCommand(StopAsync, () => _engine.Status is EngineStatus.Running or EngineStatus.Paused or EngineStatus.CoolingDown);
        PauseCommand = new AsyncRelayCommand(() => _engine.PauseAsync(), () => _engine.Status == EngineStatus.Running);
        ResumeCommand = new AsyncRelayCommand(() => _engine.ResumeAsync(), () => _engine.Status == EngineStatus.Paused);
        SaveProfileCommand = new AsyncRelayCommand(SaveCurrentProfileAsync, () => SelectedProfile is not null);
        TestSoundCommand = new AsyncRelayCommand(async () => { Diagnostics = "Sound test simulated"; await Task.Delay(50); });

        _engine.StatusChanged += (_, s) => { Status = s.ToString(); NotifyCommands(); };
        _engine.StatsChanged += (_, _) => Raise(nameof(Statistics));
        _hotkeys.HotkeyTriggered += async (_, action) =>
        {
            if (action == "Activate") await StartAsync();
            if (action == "EmergencyStop") await StopAsync();
        };
    }

    public async Task InitializeAsync()
    {
        var settings = await _settings.LoadAsync();
        _hotkeys.TryRegister("Activate", settings.ActivationHotkey);
        _hotkeys.TryRegister("EmergencyStop", settings.EmergencyHotkey);

        Profiles.Clear();
        foreach (var p in await _profiles.GetProfilesAsync()) Profiles.Add(p);
        Patterns.Clear();
        foreach (var p in await _patterns.GetPatternsAsync()) Patterns.Add(p);

        SelectedProfile = Profiles.FirstOrDefault(p => p.Id.ToString() == settings.LastProfileId)
                          ?? Profiles.FirstOrDefault(p => p.IsDefault)
                          ?? Profiles.FirstOrDefault();

        Diagnostics = $"Active profile: {SelectedProfile?.Name ?? "None"} | Hotkeys: {string.Join(", ", _hotkeys.CurrentBindings.Select(kv => $"{kv.Key}:{kv.Value}"))}";
    }

    private void NewProfile()
    {
        var profile = new ClickProfile { Name = $"Profile {Profiles.Count + 1}", UpdatedUtc = DateTimeOffset.UtcNow };
        Profiles.Add(profile);
        SelectedProfile = profile;
    }

    private async Task DuplicateAsync()
    {
        if (SelectedProfile is null) return;
        var saved = await _profiles.SaveAsync(SelectedProfile);
        var duplicate = await _profiles.DuplicateAsync(saved.Id);
        Profiles.Add(duplicate);
        SelectedProfile = duplicate;
    }

    private async Task DeleteAsync()
    {
        if (SelectedProfile is null) return;
        await _profiles.DeleteAsync(SelectedProfile.Id);
        Profiles.Remove(SelectedProfile);
        SelectedProfile = Profiles.FirstOrDefault();
    }

    private async Task SaveCurrentProfileAsync()
    {
        if (SelectedProfile is null) return;
        var errors = _validation.ValidateProfile(SelectedProfile);
        if (errors.Count > 0)
        {
            Diagnostics = string.Join(" | ", errors);
            return;
        }

        SelectedProfile.UpdatedUtc = DateTimeOffset.UtcNow;
        var saved = await _profiles.SaveAsync(SelectedProfile);
        var idx = Profiles.IndexOf(SelectedProfile);
        if (idx >= 0) Profiles[idx] = saved;
        SelectedProfile = saved;
        Diagnostics = $"Saved {saved.Name}";
    }

    private async Task StartAsync()
    {
        if (SelectedProfile is null) return;
        await SaveCurrentProfileAsync();
        _sessionCts?.Cancel();
        _sessionCts = new CancellationTokenSource();
        _ = _engine.StartAsync(SelectedProfile, _sessionCts.Token);
        _logger.LogInformation("Engine started for profile {Profile}", SelectedProfile.Name);
    }

    private async Task StopAsync()
    {
        _sessionCts?.Cancel();
        await _engine.StopAsync();
        _logger.LogInformation("Engine stopped");
    }

    private void NotifyCommands()
    {
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        PauseCommand.RaiseCanExecuteChanged();
        ResumeCommand.RaiseCanExecuteChanged();
    }
}
