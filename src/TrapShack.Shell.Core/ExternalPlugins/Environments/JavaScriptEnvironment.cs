using System.Collections.Generic;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.Core.ExternalPlugins.Environments
{
    internal class JavaScriptEnvironment : TypeScriptEnvironment
    {
        internal override string Language => AllowedLanguage.JavaScript;

        internal JavaScriptEnvironment(List<PluginMetadata> pluginMetadataList, PluginsSettings pluginSettings) : base(pluginMetadataList, pluginSettings) { }
    }
}
