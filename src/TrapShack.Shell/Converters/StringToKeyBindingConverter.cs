using System;
using System.Globalization;
using System.Windows.Data;
using TrapShack.Shell.Infrastructure.Hotkey;

namespace TrapShack.Shell.Converters;

public class StringToKeyBindingConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (parameter is not string mode || value is not string hotkeyStr)
            return null;

        var hotkey = new HotkeyModel(hotkeyStr);
        return mode switch
        {
            "key" => hotkey.CharKey,
            "modifiers" => hotkey.ModifierKeys,
            _ => null
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
