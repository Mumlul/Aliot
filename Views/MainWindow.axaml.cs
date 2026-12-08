using System.Linq;
using Aliot.Services;
using Aliot.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Aliot.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnNewAnalysisClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
            return;

        ConnectionSetupView? setupWindow = null;
        var setupViewModel = new ConnectionSetupViewModel(async (hosts, ct) =>
        {
            setupWindow?.Close();
            await viewModel.StartAnalysisAsync(hosts, ct);
        }, viewModel.CompoundFactory, viewModel.Compounds.ToList());

        setupWindow = new ConnectionSetupView { DataContext = setupViewModel };
        await setupWindow.ShowDialog(this);
    }

    
}