using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;

namespace Aliot.CustomControls;

public enum TextLabelPosition
{
    Left,
    Above
}

public sealed class CustomTextBox : UserControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<CustomTextBox, string?>(nameof(Label));

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<CustomTextBox, string?>(
            nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> WatermarkProperty =
        AvaloniaProperty.Register<CustomTextBox, string?>(nameof(Watermark));

    public static readonly StyledProperty<TextLabelPosition> LabelPositionProperty =
        AvaloniaProperty.Register<CustomTextBox, TextLabelPosition>(
            nameof(LabelPosition), TextLabelPosition.Left);

    private readonly Grid _layout = new();
    private readonly TextBlock _label = new()
    {
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBox _textBox = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    public CustomTextBox()
    {
        _label.Bind(
            TextBlock.TextProperty,
            new Binding(nameof(Label)) { Source = this });

        _textBox.Bind(
            TextBox.TextProperty,
            new Binding(nameof(Text))
            {
                Source = this,
                Mode = BindingMode.TwoWay
            });

        _textBox.Bind(
            TextBox.WatermarkProperty,
            new Binding(nameof(Watermark)) { Source = this });

        _layout.Children.Add(_label);
        _layout.Children.Add(_textBox);
        Content = _layout;

        UpdatePlacement();
    }

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public TextLabelPosition LabelPosition
    {
        get => GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LabelPositionProperty)
            UpdatePlacement();
    }

    private void UpdatePlacement()
    {
        _layout.RowDefinitions.Clear();
        _layout.ColumnDefinitions.Clear();

        if (LabelPosition == TextLabelPosition.Left)
        {
            _layout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _layout.ColumnDefinitions.Add(
                new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            _layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(_label, 0);
            Grid.SetColumn(_label, 0);
            Grid.SetRow(_textBox, 0);
            Grid.SetColumn(_textBox, 1);
            _label.Margin = new Thickness(0, 0, 8, 0);
        }
        else
        {
            _layout.ColumnDefinitions.Add(
                new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            _layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            _layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(_label, 0);
            Grid.SetColumn(_label, 0);
            Grid.SetRow(_textBox, 1);
            Grid.SetColumn(_textBox, 0);
            _label.Margin = new Thickness(0, 0, 0, 4);
        }
    }
}