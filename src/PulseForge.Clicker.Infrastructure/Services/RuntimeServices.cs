using System.Collections.Concurrent;
using System.Media;
using Microsoft.Extensions.Logging;
using PulseForge.Clicker.Domain.Enums;
using PulseForge.Clicker.Domain.Interfaces;
using PulseForge.Clicker.Domain.Models;
using PulseForge.Clicker.Infrastructure.Interop;

namespace PulseForge.Clicker.Infrastructure.Services;

public sealed class ClickEngine : IClickEngine
{
    private readonly IAudioService _audio;
    private readonly ILogger<ClickEngine> _logger;
    private readonly Lock _lock = new();
    private CancellationTokenSource? _internalCts;
    private ClickProfile? _current;
    private EngineStatus _status = EngineStatus.Idle;

    public EngineStatus Status { get => _status; private set { _status = value; StatusChanged?.Invoke(this, value); } }
    public EngineStatistics Statistics { get; } = new();
    public event EventHandler<EngineStatistics>? StatsChanged;
    public event EventHandler<EngineStatus>? StatusChanged;

    public ClickEngine(IAudioService audio, ILogger<ClickEngine> logger)
    {
        _audio = audio; _logger = logger;
    }

    public async Task StartAsync(ClickProfile profile, CancellationToken token)
    {
        lock (_lock)
        {
            _internalCts?.Cancel();
            _internalCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            _current = profile;
        }

        var localToken = _internalCts.Token;
        Statistics.ClickCount = 0;
        Statistics.StartedUtc = DateTimeOffset.UtcNow;
        Status = profile.Configuration.Enabled ? EngineStatus.Running : EngineStatus.Disabled;
        if (Status == EngineStatus.Disabled) return;

        try
        {
            if (profile.Configuration.StartupDelayMs > 0)
                await Task.Delay(profile.Configuration.StartupDelayMs, localToken);

            while (!localToken.IsCancellationRequested)
            {
                if (Status == EngineStatus.Paused) { await Task.Delay(50, localToken); continue; }

                PerformClick(profile.Configuration);
                Statistics.ClickCount++;
                Statistics.Runtime = DateTimeOffset.UtcNow - (Statistics.StartedUtc ?? DateTimeOffset.UtcNow);
                Statistics.AverageCps = Statistics.Runtime.TotalSeconds <= 0 ? 0 : Statistics.ClickCount / Statistics.Runtime.TotalSeconds;
                StatsChanged?.Invoke(this, Statistics);

                if (profile.Configuration.ClickLimitEnabled && Statistics.ClickCount >= profile.Configuration.ClickLimit)
                {
                    Status = EngineStatus.Completed;
                    break;
                }

                if (profile.Configuration.RuntimeLimitEnabled && Statistics.Runtime.TotalSeconds >= profile.Configuration.RuntimeLimitSeconds)
                {
                    Status = EngineStatus.Completed;
                    break;
                }

                await _audio.PlayAsync(profile.Configuration.Audio, localToken);
                var delay = NextDelay(profile.Configuration);
                await Task.Delay(delay, localToken);
            }

            if (profile.Configuration.CooldownDelayMs > 0 && !localToken.IsCancellationRequested)
            {
                Status = EngineStatus.CoolingDown;
                await Task.Delay(profile.Configuration.CooldownDelayMs, CancellationToken.None);
            }

            if (Status != EngineStatus.Completed) Status = EngineStatus.Idle;
        }
        catch (OperationCanceledException)
        {
            Status = EngineStatus.Idle;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Click engine faulted");
            Status = EngineStatus.Faulted;
        }
    }

    public Task StopAsync()
    {
        _internalCts?.Cancel();
        Status = EngineStatus.Idle;
        return Task.CompletedTask;
    }

    public Task PauseAsync() { if (Status == EngineStatus.Running) Status = EngineStatus.Paused; return Task.CompletedTask; }
    public Task ResumeAsync() { if (Status == EngineStatus.Paused) Status = EngineStatus.Running; return Task.CompletedTask; }

    private static int NextDelay(ClickConfiguration config)
    {
        var rng = Random.Shared;
        return config.TimingMode switch
        {
            TimingMode.FixedCps => Math.Max(1, (int)(1000d / Math.Max(0.1, config.FixedCps))),
            TimingMode.RangeCps =>
                Math.Max(1, (int)(1000d / Math.Max(0.1, Weighted(rng, config.MinCps, config.MaxCps, config.WeightedRandom)))),
            TimingMode.IntervalMs => Math.Max(1, config.IntervalMs),
            _ => Math.Max(1, config.IntervalMs)
        };
    }

    private static double Weighted(Random rng, double min, double max, WeightedRandomMode mode)
    {
        var t = rng.NextDouble();
        if (mode == WeightedRandomMode.FavorFast) t = Math.Sqrt(t);
        if (mode == WeightedRandomMode.FavorSlow) t *= t;
        return min + (max - min) * t;
    }

    private static void PerformClick(ClickConfiguration config)
    {
        var click = config.Button == ClickButton.Left
            ? (Win32Native.LEFTDOWN, Win32Native.LEFTUP)
            : (Win32Native.RIGHTDOWN, Win32Native.RIGHTUP);

        var repeat = config.BurstBehavior == BurstBehavior.FixedBurst ? Math.Max(1, config.BurstSize) : 1;
        for (var i = 0; i < repeat; i++)
        {
            Win32Native.mouse_event(click.Item1, 0, 0, 0, 0);
            Win32Native.mouse_event(click.Item2, 0, 0, 0, 0);
            if (config.DoubleClick)
            {
                Thread.Sleep(Math.Max(1, config.DoubleClickGapMs));
                Win32Native.mouse_event(click.Item1, 0, 0, 0, 0);
                Win32Native.mouse_event(click.Item2, 0, 0, 0, 0);
            }
            if (config.BurstBehavior == BurstBehavior.FixedBurst) Thread.Sleep(Math.Max(1, config.BurstDelayMs));
        }
    }
}

public sealed class BasicHotkeyService : IHotkeyService
{
    private readonly ConcurrentDictionary<string, string> _bindings = new();
    public event EventHandler<string>? HotkeyTriggered;
    public IReadOnlyDictionary<string, string> CurrentBindings => _bindings;

    public bool TryRegister(string actionName, string hotkey)
    {
        if (_bindings.Values.Contains(hotkey, StringComparer.OrdinalIgnoreCase)) return false;
        _bindings[actionName] = hotkey;
        return true;
    }

    public void UnregisterAll() => _bindings.Clear();

    // extension point for real low-level keyboard hook registration.
    public void SimulateTrigger(string actionName) => HotkeyTriggered?.Invoke(this, actionName);
}

public sealed class SystemAudioService : IAudioService
{
    public Task PlayAsync(AudioConfiguration config, CancellationToken token)
    {
        if (!config.Enabled || config.Mode == AudioMode.Off) return Task.CompletedTask;
        try
        {
            if (config.Mode == AudioMode.BuiltIn) SystemSounds.Asterisk.Play();
            else if (config.Mode is AudioMode.LocalFiles or AudioMode.PoolRandom)
            {
                var file = config.Mode == AudioMode.LocalFiles ? config.LocalFile : config.SoundPool.OrderBy(_ => Random.Shared.Next()).FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(file) && File.Exists(file))
                {
                    using var player = new SoundPlayer(file);
                    player.Play();
                }
            }
        }
        catch { }
        return Task.CompletedTask;
    }
}

public sealed class ProfileValidationService : IValidationService
{
    public IReadOnlyList<string> ValidateProfile(ClickProfile profile)
    {
        var issues = new List<string>();
        var c = profile.Configuration;
        if (string.IsNullOrWhiteSpace(profile.Name)) issues.Add("Profile name is required");
        if (c.MinCps <= 0 || c.MaxCps <= 0 || c.MinCps > c.MaxCps) issues.Add("CPS range invalid");
        if (c.FixedCps <= 0) issues.Add("Fixed CPS must be positive");
        if (c.IntervalMs <= 0) issues.Add("Interval must be >= 1ms");
        if (c.ClickLimitEnabled && c.ClickLimit <= 0) issues.Add("Click limit must be positive");
        if (c.RuntimeLimitEnabled && c.RuntimeLimitSeconds <= 0) issues.Add("Runtime limit must be positive");
        if (c.Audio.RandomizeVolume && c.Audio.MinVolumePercent > c.Audio.MaxVolumePercent) issues.Add("Audio volume range invalid");
        return issues;
    }
}
