using System;
using System.Collections.Generic;

namespace TrapShack.Shell.Core.Plugin
{
    /// <summary>
    /// Plugins that ship with the app and are updated together with it, never from the plugin store.
    /// </summary>
    public static class BundledPlugins
    {
        private static readonly HashSet<string> IDs = new(StringComparer.OrdinalIgnoreCase)
        {
            "0ECADE17459B49F587BF81DC3A125110", // BrowserBookmark
            "CEA0FDFC6D3B4085823D60DC76F28855", // Calculator
            "572be03c74c642baae319fc283e561a8", // Explorer
            "B8E6A1F24C0D4E7C9A53D17F60C2E894", // Games
            "6A122269676E40EB86EB543B945932B9", // PluginIndicator
            "9f8f9b14-2518-4907-b211-35ab6290dee7", // PluginsManager
            "b64d0a79-329a-48b0-b53f-d658318a1bf6", // ProcessKiller
            "791FC278BA414111B8D1886DFE447410", // Program
            "D409510CD0D2481F853690A07E6DC426", // Shell
            "CEA08895D2544B019B2E9C5009600DF4", // Sys
            "0308FD86DE0A4DEE8D62B9B535370992", // URL
            "565B73353DBF4806919830B9202EE3BF", // WebSearch
            "5043CETYU6A748679OPA02D27D99677A" // WindowsSettings
        };

        public static bool Contains(string pluginId) => pluginId != null && IDs.Contains(pluginId);
    }
}
