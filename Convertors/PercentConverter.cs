using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace Aliot.Converters;

public sealed class PercentConverter : IValueConverter
{
    public object Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (value is double width &&
            double.TryParse(
                parameter?.ToString(),
                CultureInfo.InvariantCulture,
                out var fraction))
        {
            if (width * fraction <= 300)
                return width * fraction;
            else
                return 300;
        }

        return BindingOperations.DoNothing;
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture) => BindingOperations.DoNothing;
}