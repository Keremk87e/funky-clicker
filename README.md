# PulseForge Clicker

PulseForge Clicker is a dark-themed, profile-driven Windows automation utility for controlled mouse click workflows. It is designed as a maintainable .NET 8 WPF MVVM application with modular architecture and resilient JSON-backed persistence.

## Highlights

- Advanced click engine: fixed/range CPS, interval mode, startup/cooldown delays, click/runtime limits, burst mode, double-click option.
- Profile management: create, duplicate, delete, import/export, metadata timestamps, default profile support.
- Pattern subsystem: JSON pattern library, duplicate/normalize capabilities, profile association.
- Audio subsystem: off, built-in, local file, random pool modes.
- Hotkey abstraction with conflict prevention and emergency-stop concept.
- Serilog file logging and diagnostics-oriented runtime status.

## Architecture

```text
/src
  /PulseForge.Clicker.Domain          # Enums, models, service contracts
  /PulseForge.Clicker.Application     # ViewModels, commands, app orchestration
  /PulseForge.Clicker.Infrastructure  # JSON persistence, engine, audio, hotkeys, logging
  /PulseForge.Clicker.UI              # WPF views, resources, app bootstrap/DI
```

- **Domain**: POCOs + interfaces, zero UI concerns.
- **Application**: MVVM and command flow.
- **Infrastructure**: concrete implementations for storage, click automation, audio, logging.
- **UI**: binding-focused WPF shell with minimal code-behind.

## Prerequisites

- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 17.8+ or `dotnet` CLI with Windows Desktop workload

## Build

```powershell
dotnet restore
 dotnet build PulseForge.Clicker.sln -c Release
```

## Run

```powershell
dotnet run --project .\src\PulseForge.Clicker.UI\PulseForge.Clicker.UI.csproj
```

## Config and data storage

Data is stored in:

`%AppData%\PulseForgeClicker\`

Subfolders:
- `profiles/` - individual JSON profile files
- `patterns/` - saved timing pattern definitions
- `logs/` - rolling Serilog log files
- `diagnostics/` - reserved for future snapshots
- `settings.json` - global app preferences and window behavior

## Profiles

Profiles encapsulate click behavior plus audio behavior. They include:
- configuration values (timing, mode, delays, limits)
- metadata (`CreatedUtc`, `UpdatedUtc`)
- tags and notes for quick categorization
- default profile flag

Profiles are auto-loaded and can be exported/imported as portable JSON.

## Patterns

Patterns are reusable interval sequences (`IntervalsMs`) that can be:
- created/saved
- duplicated
- normalized around a target average interval
- linked from profile configuration (`PatternId`)

The service is ready for additional editing UI and recording hooks.

## Known limitations

- Current hotkey service is an abstraction with conflict detection and extension points; global low-level keyboard hook registration is intentionally isolated for safer incremental rollout.
- Audio volume randomization fields are modeled and validated; Windows playback pipeline in this implementation uses safe `SoundPlayer` fallback.
- Window targeting and scheduler are not yet wired in UI.

## Extension ideas

- Add scheduler panel for timed sessions.
- Add global hook-backed hotkeys in infrastructure service.
- Add tray icon with quick actions.
- Add full pattern recorder with timeline editor.
- Add localization resources + language switcher.
- Add usage history charting and diagnostics snapshots in UI.
