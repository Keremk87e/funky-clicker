using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulseForge.Clicker.Application.ViewModels;
using PulseForge.Clicker.Domain.Interfaces;
using PulseForge.Clicker.Infrastructure.Logging;
using PulseForge.Clicker.Infrastructure.Persistence;
using PulseForge.Clicker.Infrastructure.Services;

namespace PulseForge.Clicker.UI;

public partial class App : Application
{
    private ServiceProvider? _provider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddSingleton<ISettingsService, JsonSettingsService>();
        var temp = new JsonSettingsService();
        var loggerFactory = LoggingSetup.BuildLoggerFactory(temp);
        services.AddSingleton(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));

        services.AddSingleton<IProfileService, JsonProfileService>();
        services.AddSingleton<IPatternService, JsonPatternService>();
        services.AddSingleton<IAudioService, SystemAudioService>();
        services.AddSingleton<IHotkeyService, BasicHotkeyService>();
        services.AddSingleton<IValidationService, ProfileValidationService>();
        services.AddSingleton<IClickEngine, ClickEngine>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _provider = services.BuildServiceProvider();
        var main = _provider.GetRequiredService<MainWindow>();
        await _provider.GetRequiredService<MainViewModel>().InitializeAsync();
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _provider?.Dispose();
        base.OnExit(e);
    }
}
