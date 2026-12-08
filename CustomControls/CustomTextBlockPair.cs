using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Aliot.CustomControls;

public sealed class CustomTextBlockPair : UserControl
{
    public static readonly StyledProperty<string?> FirstTextProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, string?>(
            nameof(FirstText));

    public static readonly StyledProperty<string?> SecondTextProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, string?>(
            nameof(SecondText));

    public static readonly StyledProperty<double> FirstFontSizeProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, double>(
            nameof(FirstFontSize), 14);

    public static readonly StyledProperty<double> SecondFontSizeProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, double>(
            nameof(SecondFontSize), 14);

    public static readonly StyledProperty<IBrush?> FirstForegroundProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, IBrush?>(
            nameof(FirstForeground));

    public static readonly StyledProperty<IBrush?> SecondForegroundProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, IBrush?>(
            nameof(SecondForeground));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, Orientation>(
            nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<CustomTextBlockPair, double>(
            nameof(Spacing), 4);

    private readonly Grid _layout = new();

    private readonly TextBlock _firstTextBlock = new();

    private readonly TextBlock _secondTextBlock = new()
    {
        TextWrapping = TextWrapping.Wrap,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    public CustomTextBlockPair()
    {
        _firstTextBlock.Bind(
            TextBlock.TextProperty,
            new Binding(nameof(FirstText)) { Source = this });

        _firstTextBlock.Bind(
            TextBlock.FontSizeProperty,
            new Binding(nameof(FirstFontSize)) { Source = this });

        _secondTextBlock.Bind(
            TextBlock.TextProperty,
            new Binding(nameof(SecondText)) { Source = this });

        _secondTextBlock.Bind(
            TextBlock.FontSizeProperty,
            new Binding(nameof(SecondFontSize)) { Source = this });

        _layout.Children.Add(_firstTextBlock);
        _layout.Children.Add(_secondTextBlock);

        Content = _layout;
        UpdatePlacement();
    }

    protected override void OnPropertyChanged(
        AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == FirstForegroundProperty)
        {
            ApplyForeground(
                _firstTextBlock,
                change.GetNewValue<IBrush?>());
        }
        else if (change.Property == SecondForegroundProperty)
        {
            ApplyForeground(
                _secondTextBlock,
                change.GetNewValue<IBrush?>());
        }

        if (change.Property == OrientationProperty ||
            change.Property == SpacingProperty)
        {
            UpdatePlacement();
        }
    }

    private void UpdatePlacement()
    {
        _layout.RowDefinitions.Clear();
        _layout.ColumnDefinitions.Clear();

        if (Orientation == Orientation.Horizontal)
        {
            _layout.ColumnDefinitions.Add(
                new ColumnDefinition(GridLength.Auto));

            _layout.ColumnDefinitions.Add(
                new ColumnDefinition(
                    new GridLength(1, GridUnitType.Star)));

            _layout.RowDefinitions.Add(
                new RowDefinition(GridLength.Auto));

            Grid.SetRow(_firstTextBlock, 0);
            Grid.SetColumn(_firstTextBlock, 0);

            Grid.SetRow(_secondTextBlock, 0);
            Grid.SetColumn(_secondTextBlock, 1);

            _firstTextBlock.Margin =
                new Thickness(0, 0, Spacing, 0);

            _secondTextBlock.Margin = new Thickness(0);
        }
        else
        {
            _layout.ColumnDefinitions.Add(
                new ColumnDefinition(
                    new GridLength(1, GridUnitType.Star)));

            _layout.RowDefinitions.Add(
                new RowDefinition(GridLength.Auto));

            _layout.RowDefinitions.Add(
                new RowDefinition(GridLength.Auto));

            Grid.SetRow(_firstTextBlock, 0);
            Grid.SetColumn(_firstTextBlock, 0);

            Grid.SetRow(_secondTextBlock, 1);
            Grid.SetColumn(_secondTextBlock, 0);

            _firstTextBlock.Margin =
                new Thickness(0, 0, 0, Spacing);

            _secondTextBlock.Margin = new Thickness(0);
        }
    }

    private static void ApplyForeground(
        TextBlock textBlock,
        IBrush? foreground)
    {
        if (foreground is null)
            textBlock.ClearValue(TextBlock.ForegroundProperty);
        else
            textBlock.SetValue(TextBlock.ForegroundProperty, foreground);
    }

    public string? FirstText
    {
        get => GetValue(FirstTextProperty);
        set => SetValue(FirstTextProperty, value);
    }

    public string? SecondText
    {
        get => GetValue(SecondTextProperty);
        set => SetValue(SecondTextProperty, value);
    }

    public double FirstFontSize
    {
        get => GetValue(FirstFontSizeProperty);
        set => SetValue(FirstFontSizeProperty, value);
    }

    public double SecondFontSize
    {
        get => GetValue(SecondFontSizeProperty);
        set => SetValue(SecondFontSizeProperty, value);
    }

    public IBrush? FirstForeground
    {
        get => GetValue(FirstForegroundProperty);
        set => SetValue(FirstForegroundProperty, value);
    }

    public IBrush? SecondForeground
    {
        get => GetValue(SecondForegroundProperty);
        set => SetValue(SecondForegroundProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }
}