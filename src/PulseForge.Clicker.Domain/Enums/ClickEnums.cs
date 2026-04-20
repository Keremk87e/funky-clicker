namespace PulseForge.Clicker.Domain.Enums;

public enum ClickButton { Left, Right }
public enum ActivationMode { Hold, Toggle }
public enum TimingMode { FixedCps, RangeCps, IntervalMs, Pattern }
public enum BurstBehavior { Disabled, FixedBurst }
public enum WeightedRandomMode { None, FavorFast, FavorSlow }
public enum AudioMode { Off, BuiltIn, LocalFiles, PoolRandom }
public enum EngineStatus { Disabled, Idle, Running, Paused, CoolingDown, Completed, Faulted }
