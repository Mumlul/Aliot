using System;
using Aliot.Models;
using Aliot.ViewModels;
using Aliot.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.DependencyInjection;

namespace Aliot.Services;

public interface IWindowService
{
    void ShowExplorer(IDeviceEntry device);
}

public class WindowService : IWindowService
{
    private readonly IServiceProvider _provider;

    public WindowService(IServiceProvider provider) => _provider = provider;
    
    public void ShowExplorer(IDeviceEntry device)
    {
        var vm = ActivatorUtilities.CreateInstance<FileManagerViewModel>(_provider,device);

        var window = new FileManagerWindow { DataContext = vm };
        window.Closed += async (_, _) => await vm.DisposeAsync();

        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if(owner is not null)
            window.Show(owner);
        else
            window.Show();
    }
}