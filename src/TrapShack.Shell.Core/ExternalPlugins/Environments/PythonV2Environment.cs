using System.Collections.Generic;
using TrapShack.Shell.Core.Plugin;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.Core.ExternalPlugins.Environments
{
    internal class PythonV2Environment : PythonEnvironment
    {
        internal override string Language => AllowedLanguage.PythonV2;

        internal override PluginPair CreatePluginPair(string filePath, PluginMetadata metadata)
        {
            return new PluginPair
            {
                Plugin = new PythonPluginV2(filePath),
                Metadata = metadata
            };
        }
        
        internal PythonV2Environment(List<PluginMetadata> pluginMetadataList, PluginsSettings pluginSettings) : base(pluginMetadataList, pluginSettings) { }
    }
}
