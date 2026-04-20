using PulseForge.Clicker.Domain.Enums;

namespace PulseForge.Clicker.Domain.Models;

public sealed class ClickProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Balanced";
    public string ColorTag { get; set; } = "#58A6FF";
    public string Notes { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsReadOnly { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public ClickConfiguration Configuration { get; set; } = ClickConfiguration.Default();
}

public sealed class ClickConfiguration
{
    public bool Enabled { get; set; } = true;
    public ClickButton Button { get; set; } = ClickButton.Left;
    public ActivationMode Activation { get; set; } = ActivationMode.Toggle;
    public TimingMode TimingMode { get; set; } = TimingMode.RangeCps;
    public WeightedRandomMode WeightedRandom { get; set; } = WeightedRandomMode.None;
    public double FixedCps { get; set; } = 10;
    public double MinCps { get; set; } = 8;
    public double MaxCps { get; set; } = 14;
    public int IntervalMs { get; set; } = 100;
    public int StartupDelayMs { get; set; } = 250;
    public int CooldownDelayMs { get; set; } = 100;
    public BurstBehavior BurstBehavior { get; set; } = BurstBehavior.Disabled;
    public int BurstSize { get; set; } = 3;
    public int BurstDelayMs { get; set; } = 30;
    public bool DoubleClick { get; set; }
    public int DoubleClickGapMs { get; set; } = 35;
    public bool ClickLimitEnabled { get; set; }
    public int ClickLimit { get; set; } = 500;
    public bool RuntimeLimitEnabled { get; set; }
    public int RuntimeLimitSeconds { get; set; } = 60;
    public string? PatternId { get; set; }
    public double PatternJitterPercent { get; set; } = 7;
    public AudioConfiguration Audio { get; set; } = new();

    public static ClickConfiguration Default() => new();
}

public sealed class AudioConfiguration
{
    public bool Enabled { get; set; }
    public AudioMode Mode { get; set; } = AudioMode.Off;
    public string? LocalFile { get; set; }
    public List<string> SoundPool { get; set; } = new();
    public int VolumePercent { get; set; } = 60;
    public bool RandomizeVolume { get; set; }
    public int MinVolumePercent { get; set; } = 30;
    public int MaxVolumePercent { get; set; } = 90;
}

public sealed class PatternDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Pulse Pattern";
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<int> IntervalsMs { get; set; } = new() { 90, 95, 110, 87 };
}

public sealed class EngineStatistics
{
    public long ClickCount { get; set; }
    public TimeSpan Runtime { get; set; }
    public double AverageCps { get; set; }
    public DateTimeOffset? StartedUtc { get; set; }
}

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public string Theme { get; set; } = "Dark";
    public string Accent { get; set; } = "NeonBlue";
    public bool StartMinimized { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool AlwaysOnTop { get; set; }
    public bool LaunchOnStartup { get; set; }
    public bool CompactMode { get; set; }
    public bool RememberWindowBounds { get; set; } = true;
    public string ActivationHotkey { get; set; } = "F6";
    public string EmergencyHotkey { get; set; } = "F12";
    public string? LastProfileId { get; set; }
    public string? DefaultProfileId { get; set; }
    public double WindowTop { get; set; } = 80;
    public double WindowLeft { get; set; } = 80;
    public double WindowWidth { get; set; } = 1200;
    public double WindowHeight { get; set; } = 760;
}
