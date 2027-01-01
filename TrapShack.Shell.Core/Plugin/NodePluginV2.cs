using System.Diagnostics;
using System.IO;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.Core.Plugin
{
    /// <summary>
    /// Execution of JavaScript & TypeScript plugins
    /// </summary>
    internal sealed class NodePluginV2 : ProcessStreamPluginV2
    {
        public NodePluginV2(string filename)
        {
            StartInfo = new ProcessStartInfo { FileName = filename, };
        }

        protected override ProcessStartInfo StartInfo { get; set; }

        public override async Task InitAsync(PluginInitContext context)
        {
            StartInfo.ArgumentList.Add(context.CurrentPluginMetadata.ExecuteFilePath);
            await base.InitAsync(context);
        }

        protected override MessageHandlerType MessageHandler { get; } = MessageHandlerType.HeaderDelimited;
    }
}
