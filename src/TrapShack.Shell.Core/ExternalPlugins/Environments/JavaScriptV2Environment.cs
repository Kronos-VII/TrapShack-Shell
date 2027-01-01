using System.Collections.Generic;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.Core.ExternalPlugins.Environments
{
    internal class JavaScriptV2Environment : TypeScriptV2Environment
    {
        internal override string Language => AllowedLanguage.JavaScriptV2;

        internal JavaScriptV2Environment(List<PluginMetadata> pluginMetadataList, PluginsSettings pluginSettings) : base(pluginMetadataList, pluginSettings) { }
    }
}
