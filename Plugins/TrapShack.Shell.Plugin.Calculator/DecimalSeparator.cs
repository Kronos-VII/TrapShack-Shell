using TrapShack.Shell.Localization.Attributes;

namespace TrapShack.Shell.Plugin.Calculator
{
    [EnumLocalize]
    public enum DecimalSeparator
    {
        [EnumLocalizeKey(nameof(Localize.trapshackshell_plugin_calculator_decimal_separator_use_system_locale))]
        UseSystemLocale,

        [EnumLocalizeKey(nameof(Localize.trapshackshell_plugin_calculator_decimal_separator_dot))]
        Dot,

        [EnumLocalizeKey(nameof(Localize.trapshackshell_plugin_calculator_decimal_separator_comma))]
        Comma
    }
}
