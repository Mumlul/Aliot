using System;
using Aliot.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;

namespace Aliot.Views;

public partial class FileManagerWindow : Window
{
    public FileManagerWindow()
    {
        InitializeComponent();
    }
    
    private void OnItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is FileManagerViewModel { SelectedItem: { } item } vm)
            vm.OpenCommand.Execute(item).Subscribe();
    }
}