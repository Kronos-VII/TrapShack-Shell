using TrapShack.Shell.Plugin;
using System;

namespace TrapShack.Shell.Core.ExternalPlugins
{
    public class ShellPluginException : Exception
    {
        public PluginMetadata Metadata { get; set; }
        
        public ShellPluginException(PluginMetadata metadata, Exception e) : base(e.Message, e)
        {
            Metadata = metadata;
        }

        public override string ToString()
        {
            return $@"{Metadata.Name} Exception: 
Websites: {Metadata.Website}
Author: {Metadata.Author}
Version: {Metadata.Version}
{base.ToString()}";
        }
    }
}