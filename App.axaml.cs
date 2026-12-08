using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Database;
using Aliot.Services.DB;
using Aliot.Services.Analysis;
using Aliot.Services.Devices;
using Aliot.Services.Disks;
using Aliot.Services.Kpu;
using Aliot.Services.Logging;
using Aliot.Services.Network;
using Aliot.Services.Ssh;
using Aliot.Services.VideoService;
using Aliot.ViewModels;
using Aliot.ViewModels.Pages;
using Aliot.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aliot;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();
        _serviceProvider = serviceProvider;

        serviceProvider.GetRequiredService<ILogger<App>>().LogInformation(
            "Приложение запущено. Версия {Version}",
            typeof(App).Assembly.GetName().Version?.ToString() ?? "unknown");

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainViewModel = serviceProvider.GetRequiredService<MainViewModel>();
            var compoundFactory = serviceProvider.GetRequiredService<ICompoundFactory>();
            ConnectionSetupView? setupWindow = null;

            
           
            bool mainWindowOpened = false;

            async Task StartMainWindowAsync(
                IReadOnlyList<CompoundEntry> compounds,
                CancellationToken ct)
            {
                if (mainWindowOpened)
                    return;

                mainWindowOpened = true;

                var mainWindow = new MainWindow
                {
                    DataContext = mainViewModel
                };

                desktop.MainWindow = mainWindow;
                mainWindow.Show();

                if (setupWindow is not null)
                {
                    setupWindow.Close();
                    setupWindow = null;
                }

                await mainViewModel.StartAnalysisAsync(compounds, ct);
            }



            var setupViewModel = new ConnectionSetupViewModel(
                StartMainWindowAsync, compoundFactory);
            setupWindow = new ConnectionSetupView { DataContext = setupViewModel };
            desktop.MainWindow = setupWindow;

            desktop.Exit += (_, _) =>
            {
                serviceProvider.GetService<ILogger<App>>()?.LogInformation(
                    "Приложение завершает работу");
                _serviceProvider?.DisposeAsync().AsTask().GetAwaiter().GetResult();
                _serviceProvider = null;
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Information);
            logging.AddProvider(new FileLoggerProvider(AppPaths.ProgramLogFolder));
        });

        services.AddSingleton<ISshConnectionFactory, SshConnectionFactory>();
        services.AddSingleton<ICompoundStore, CompoundStore>();
        services.AddSingleton<AnalysisService>();
        services.AddSingleton<ServersViewModel>();
        services.AddSingleton<TsnViewModel>();
        services.AddSingleton<MonitorsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<KpuViewModel>();
        services.AddSingleton<VideoRecordingViewModel>();

        services.AddKeyedTransient<IDeviceEntry, ServerEntry>(DeviceType.Server);
        services.AddKeyedTransient<IDeviceEntry, TsnEntry>(DeviceType.Tsn);
        services.AddKeyedTransient<IDeviceEntry, MonitorEntry>(DeviceType.Monitor);
        services.AddKeyedTransient<IDeviceEntry, KpuEntry>(DeviceType.Kpu);
        services.AddKeyedTransient<IDeviceEntry, CameraEntry>(DeviceType.Camera);

        services.AddSingleton<IDeviceFactory, DeviceFactory>();
        services.AddSingleton<ICompoundFactory, CompoundFactory>();
        services.AddSingleton<IDeviceRepository, DeviceRepository>();

        services.AddKeyedSingleton<IDiskReader, WindowsDiskReader>(DeviceType.Server);
        services.AddKeyedSingleton<IDiskReader, LinuxDiskReader>(DeviceType.Tsn);
        
        services.AddKeyedSingleton<IVideoService, ServerVideoService>(
            DeviceType.Server);

        services.AddKeyedSingleton<IVideoService, TsnVideoService>(
            DeviceType.Tsn);

        services.AddSingleton<IDiskService, DiskService>();
        services.AddSingleton<IAdapterReader, WindowsAdapterReader>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IKpuService, KpuService>();
        services.AddSingleton<IDeviceImporter, DeviceImporter>();
        services.AddSingleton<IServerDatabaseService, ServerDatabaseService>();
    }
}
