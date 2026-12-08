using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Aliot.Views.Pages;

public partial class ServerPageView : UserControl
{
    public ServerPageView()
    {
        InitializeComponent();
    }
    
    private void ConfigurationsGrid_Loaded(
        object? sender, RoutedEventArgs e)
    {
        if (sender is not DataGrid grid)
            return;

        void UpdateColumns()
        {
            grid.Columns.Clear();

            if (grid.ItemsSource is not
                IEnumerable<IReadOnlyDictionary<string, object?>> rows)
                return;

            var firstRow = rows.FirstOrDefault();

            if (firstRow is null)
                return;

            foreach (var column in firstRow.Keys)
            {
                grid.Columns.Add(new DataGridTextColumn
                {
                    Header = column,
                    Binding = new Binding($"[{column}]"),
                    Width = DataGridLength.Auto
                });
            }
        }

        grid.PropertyChanged += (_, args) =>
        {
            if (args.Property == DataGrid.ItemsSourceProperty)
                UpdateColumns();
        };

        UpdateColumns();
    }
}