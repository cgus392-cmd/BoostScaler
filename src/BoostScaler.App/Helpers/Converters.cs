using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace BoostScaler_App.Helpers;

/// <summary>true -&gt; Visible, false -&gt; Collapsed. Usa parametro "invert" para invertir.</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        bool b = value is bool v && v;
        if (parameter is string s && s.Equals("invert", StringComparison.OrdinalIgnoreCase))
            b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is Visibility vis && vis == Visibility.Visible;
}

/// <summary>Niega un booleano.</summary>
public sealed class BoolNegationConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is not bool b || !b;

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is not bool b || !b;
}
