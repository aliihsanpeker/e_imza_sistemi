using System;
using System.Globalization;
using System.Windows.Data;

namespace EImza.Desktop;

/// <summary>Ad soyaddan baş harf(ler)i üretir (avatar rozeti için).</summary>
public class InitialConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var name = (value as string)?.Trim();
        if (string.IsNullOrEmpty(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0].Substring(0, 1).ToUpper(culture);
        return (parts[0].Substring(0, 1) + parts[^1].Substring(0, 1)).ToUpper(culture);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
