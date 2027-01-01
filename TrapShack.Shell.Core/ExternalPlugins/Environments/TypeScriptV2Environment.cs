using System.Collections.Generic;
using System.IO;
using TrapShack.Shell.Core.Plugin;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.SharedCommands;
using Microsoft.VisualStudio.Threading;

namespace TrapShack.Shell.Core.ExternalPlugins.Environments
{
    internal class TypeScriptV2Environment : AbstractPluginEnvironment
    {
        private static readonly string ClassName = nameof(TypeScriptV2Environment);

        internal override string Language => AllowedLanguage.TypeScriptV2;

        internal override string EnvName => DataLocation.NodeEnvironmentName;

        internal override string EnvPath => Path.Combine(DataLocation.PluginEnvironmentsPath, EnvName);

        internal override string InstallPath => Path.Combine(EnvPath, NodeRuntime.FolderName);
        internal override string ExecutablePath => NodeRuntime.GetExecutablePath(InstallPath);

        internal override string PluginsSettingsFilePath
        {
            get => PluginSettings.NodeExecutablePath;
            set => PluginSettings.NodeExecutablePath = value;
        }

        internal TypeScriptV2Environment(List<PluginMetadata> pluginMetadataList, PluginsSettings pluginSettings) : base(pluginMetadataList, pluginSettings) { }

        private JoinableTaskFactory JTF { get; } = new JoinableTaskFactory(new JoinableTaskContext());

        internal override void InstallEnvironment()
        {
            FilesFolders.RemoveFolderIfExists(InstallPath, (s) => API.ShowMsgBox(s));

            JTF.Run(async () =>
            {
                try
                {
                    await NodeRuntime.InstallAsync(API, InstallPath);

                    PluginsSettingsFilePath = ExecutablePath;
                }
                catch (System.Exception e)
                {
                    API.ShowMsgError(Localize.failToInstallTypeScriptEnv());
                    API.LogException(ClassName, "Failed to install TypeScript environment", e);
                }
            });
        }

        internal override PluginPair CreatePluginPair(string filePath, PluginMetadata metadata)
        {
            return new PluginPair
            {
                Plugin = new NodePluginV2(filePath),
                Metadata = metadata
            };
        }
    }
}
