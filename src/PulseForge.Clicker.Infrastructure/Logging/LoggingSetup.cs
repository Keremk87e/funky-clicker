using Microsoft.Extensions.Logging;
using PulseForge.Clicker.Domain.Interfaces;
using Serilog;

namespace PulseForge.Clicker.Infrastructure.Logging;

public static class LoggingSetup
{
    public static ILoggerFactory BuildLoggerFactory(ISettingsService settings)
    {
        Directory.CreateDirectory(settings.GetLogsPath());
        var logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(Path.Combine(settings.GetLogsPath(), "pulseforge-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
            .CreateLogger();

        return LoggerFactory.Create(b => b.AddSerilog(logger, dispose: true));
    }
}
