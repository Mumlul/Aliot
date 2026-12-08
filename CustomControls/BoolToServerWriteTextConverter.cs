using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace Aliot.Converters;

public sealed class BoolToServerWriteTextConverter : IValueConverter
{
    public object Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        return value is true
            ? "Пишет на сервер"
            : "Пишет на ТСН";
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}