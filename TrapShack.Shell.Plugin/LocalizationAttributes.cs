using System;

namespace TrapShack.Shell.Localization.Attributes
{
    /// <summary>
    /// Generates a bindable, localized wrapper named <c>{Enum}Localized</c> for the enum.
    /// </summary>
    [AttributeUsage(AttributeTargets.Enum)]
    public sealed class EnumLocalizeAttribute : Attribute
    {
    }

    /// <summary>
    /// Sets the translation key that provides the display text of an enum member.
    /// </summary>
    /// <param name="key">Key of the string in the language files</param>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class EnumLocalizeKeyAttribute(string key) : Attribute
    {
        /// <summary>
        /// Key of the string in the language files
        /// </summary>
        public string Key { get; } = key;
    }

    /// <summary>
    /// Sets a fixed display text, the same in every language, for an enum member.
    /// </summary>
    /// <param name="value">Display text</param>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class EnumLocalizeValueAttribute(string value) : Attribute
    {
        /// <summary>
        /// Display text
        /// </summary>
        public string Value { get; } = value;
    }
}
