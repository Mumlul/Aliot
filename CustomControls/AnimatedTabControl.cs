using System;
using System.Threading;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Aliot.CustomControls;

public class AnimatedTabControl : TabControl
{
    protected override Type StyleKeyOverride =>
        typeof(TabControl);

    private ContentPresenter? _contentPresenter;
    private CancellationTokenSource? _animationCts;
    private int _previousIndex = -1;

    public static readonly StyledProperty<double>
        AnimationDurationProperty =
            AvaloniaProperty.Register<AnimatedTabControl, double>(
                nameof(AnimationDuration), 375);

    public static readonly StyledProperty<double>
        AnimationOffsetProperty =
            AvaloniaProperty.Register<AnimatedTabControl, double>(
                nameof(AnimationOffset), 25);

    public double AnimationDuration
    {
        get => GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public double AnimationOffset
    {
        get => GetValue(AnimationOffsetProperty);
        set => SetValue(AnimationOffsetProperty, value);
    }

    public AnimatedTabControl()
    {
        SelectionChanged += OnTabSelectionChanged;
    }

    protected override void OnApplyTemplate(
        TemplateAppliedEventArgs e)
    {
        _animationCts?.Cancel();

        base.OnApplyTemplate(e);

        _contentPresenter =
            e.NameScope.Find<ContentPresenter>(
                "PART_SelectedContentHost");

        _previousIndex = SelectedIndex;

        ClipToBounds = true;
    }

    private async void OnTabSelectionChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        if (e.Source != this)
            return;

        int currentIndex = SelectedIndex;
        int previousIndex = _previousIndex;

        _previousIndex = currentIndex;

        if (currentIndex == previousIndex)
            return;

        _animationCts?.Cancel();

        if (_contentPresenter is not { } presenter ||
            currentIndex < 0 ||
            previousIndex < 0 ||
            AnimationDuration <= 0 ||
            !this.IsAttachedToVisualTree())
        {
            return;
        }

        double offset = currentIndex > previousIndex
            ? AnimationOffset
            : -AnimationOffset;

        var cts = new CancellationTokenSource();
        _animationCts = cts;

        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(
                AnimationDuration),

            Easing = new SineEaseInOut(),

            FillMode = FillMode.None,

            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(
                            Visual.OpacityProperty, 0.0),

                        new Setter(
                            TranslateTransform.XProperty,
                            offset)
                    }
                },

                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(
                            Visual.OpacityProperty, 1.0),

                        new Setter(
                            TranslateTransform.XProperty,
                            0.0)
                    }
                }
            }
        };

        try
        {
            await animation.RunAsync(
                presenter, cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (_animationCts == cts)
                _animationCts = null;

            cts.Dispose();
        }
    }

    protected override void OnDetachedFromVisualTree(
        VisualTreeAttachmentEventArgs e)
    {
        _animationCts?.Cancel();

        base.OnDetachedFromVisualTree(e);
    }
}