using System.Globalization;

namespace TrapShack.Shell.Plugin
{
    /// <summary>
    /// Represent plugins that support internationalization
    /// </summary>
    public interface IPluginI18n : IFeatures
    {
        /// <summary>
        /// Get a localised version of the plugin's title
        /// </summary>
        string GetTranslatedPluginTitle();

        /// <summary>
        /// Get a localised version of the plugin's description
        /// </summary>
        string GetTranslatedPluginDescription();

        /// <summary>
        /// The method will be invoked when app language changed
        /// </summary>
        void OnCultureInfoChanged(CultureInfo newCulture)
        {

        }
    }
}