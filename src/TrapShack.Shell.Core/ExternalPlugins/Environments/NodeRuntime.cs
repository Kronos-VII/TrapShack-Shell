using System.IO;
using System.Threading.Tasks;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.SharedCommands;

namespace TrapShack.Shell.Core.ExternalPlugins.Environments
{
    /// <summary>
    /// The Node.js version that is installed for plugins. To change it, take the checksum from
    /// https://nodejs.org/dist/v{Version}/SHASUMS256.txt
    /// </summary>
    internal static class NodeRuntime
    {
        private const string Version = "24.24.0";
        private const string Checksum = "97cde0e6f2bfc44422cdb37ea507ca06f257b8bd70852ee532d44684e46561fc";
        private const string Name = $"node-v{Version}-win-x64";

        internal const string FolderName = $"Node-v{Version}";

        internal static string GetExecutablePath(string installPath) => Path.Combine(installPath, Name, "node.exe");

        internal static Task InstallAsync(IPublicAPI api, string installPath) =>
            VerifiedDownload.DownloadAndExtractAsync(api, $"https://nodejs.org/dist/v{Version}/{Name}.zip", Checksum, installPath);
    }
}
