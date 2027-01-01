using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TrapShack.Shell.Plugin.PluginsManager
{
    internal class ContextMenu : IContextMenu
    {
        private PluginInitContext Context { get; set; }

        public ContextMenu(PluginInitContext context)
        {
            Context = context;
        }

        private readonly GlyphInfo sourcecodeGlyph = new("/Resources/#Segoe Fluent Icons","\uE943");
        private readonly GlyphInfo issueGlyph = new("/Resources/#Segoe Fluent Icons", "\ued15");

        public List<Result> LoadContextMenus(Result selectedResult)
        {
            if(selectedResult.ContextData is not UserPlugin pluginManifestInfo) 
                return new List<Result>();

            return new List<Result>
            {
                new Result
                {
                    Title = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_openwebsite_title"),
                    SubTitle = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_openwebsite_subtitle"),
                    IcoPath = selectedResult.IcoPath,
                    Action = _ => 
                    {
                        Context.API.OpenUrl(pluginManifestInfo.Website);
                        return true;
                    }
                },
                new Result
                {
                    Title = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_gotosourcecode_title"),
                    SubTitle = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_gotosourcecode_subtitle"),
                    IcoPath = "Images\\sourcecode.png",
                    Glyph = sourcecodeGlyph,
                    Action = _ =>
                    {
                        Context.API.OpenUrl(pluginManifestInfo.UrlSourceCode);
                        return true;
                    }
                },
                new Result
                {
                    Title = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_newissue_title"),
                    SubTitle = Context.API.GetTranslation("plugin_pluginsmanager_plugin_contextmenu_newissue_subtitle"),
                    IcoPath = "Images\\request.png",
                    Glyph = issueGlyph,
                    Action = _ =>
                    {
                        // standard UrlSourceCode format in PluginsManifest's plugins.json file ends in /tree/<branch>
                        var link = pluginManifestInfo.UrlSourceCode.StartsWith("https://github.com") 
                                        ? Regex.Replace(pluginManifestInfo.UrlSourceCode, @"\/tree\/\w+$", "") + "/issues"
                                        : pluginManifestInfo.UrlSourceCode;
                        Context.API.OpenUrl(link);
                        return true;
                    }
                }
            };
        }
    }
}
