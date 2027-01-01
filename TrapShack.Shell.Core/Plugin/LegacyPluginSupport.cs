using System;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using dnlib.DotNet;
using Constant = TrapShack.Shell.Infrastructure.Constant;

namespace TrapShack.Shell.Core.Plugin
{
    /// <summary>
    /// Lets community plugins written for Flow Launcher, the project this app is based on, run unchanged.
    /// This is the only source file that needs the original names: the plugins and their catalogue use them.
    /// </summary>
    public static class LegacyPluginSupport
    {
        private static readonly string ClassName = nameof(LegacyPluginSupport);

        private const string OldName = "Flow.Launcher";
        private const string NewName = "TrapShack.Shell";
        private const string OldTypeWord = "FlowLauncher";
        private const string NewTypeWord = "TrapShackShell";

        /// <summary>
        /// Addresses of the community plugin catalogue, fastest answer wins.
        /// </summary>
        public static readonly string[] PluginStoreUrls =
        [
            "https://raw.githubusercontent.com/Flow-Launcher/Flow.Launcher.PluginsManifest/main/plugins.json",
            "https://fastly.jsdelivr.net/gh/Flow-Launcher/Flow.Launcher.PluginsManifest@main/plugins.json",
            "https://gcore.jsdelivr.net/gh/Flow-Launcher/Flow.Launcher.PluginsManifest@main/plugins.json",
            "https://cdn.jsdelivr.net/gh/Flow-Launcher/Flow.Launcher.PluginsManifest@main/plugins.json"
        ];

        /// <summary>
        /// Outdated Python helper that old plugins carry, replaced by the one in their own library folder.
        /// </summary>
        internal const string PythonBindingFile = "flowlauncher.py";

        /// <summary>
        /// Gets the API method name from a JSON-RPC method such as "TrapShack.Shell.ChangeQuery".
        /// </summary>
        internal static bool TryGetApiMethod(string rpcMethod, out string apiMethod)
        {
            foreach (var name in (string[])[NewName, OldName])
            {
                if (rpcMethod != null && rpcMethod.StartsWith(name + ".", StringComparison.Ordinal))
                {
                    apiMethod = rpcMethod[(name.Length + 1)..];
                    return true;
                }
            }

            apiMethod = null;
            return false;
        }

        /// <summary>
        /// Tells a plugin process about the app, under both the current and the original variable names.
        /// </summary>
        internal static void SetEnvironment(StringDictionary variables)
        {
            foreach (var prefix in (string[])["TRAPSHACK_SHELL", "FLOW"])
            {
                variables[$"{prefix}_VERSION"] = Constant.PluginApiVersion;
                variables[$"{prefix}_PROGRAM_DIRECTORY"] = Constant.ProgramDirectory;
                variables[$"{prefix}_APPLICATION_DIRECTORY"] = Constant.ApplicationDirectory;
            }
        }

        /// <summary>
        /// Updates the .NET assemblies of a plugin so that they reference this app's assemblies.
        /// Assemblies that already do are only inspected, so this is cheap on every later start.
        /// </summary>
        internal static void UpdateAssemblies(string pluginDirectory)
        {
            foreach (var path in Directory.EnumerateFiles(pluginDirectory, "*.dll"))
            {
                // The app always supplies its own API assemblies
                if (IsOldAssembly(Path.GetFileNameWithoutExtension(path))) continue;

                try
                {
                    if (ReferencesOldAssemblies(path)) UpdateAssembly(path);
                }
                catch (Exception e)
                {
                    PublicApi.Instance.LogException(ClassName, $"Failed to update plugin assembly <{path}>", e);
                }
            }
        }

        private static bool IsOldAssembly(string name) =>
            name is OldName or $"{OldName}.Plugin" or $"{OldName}.Core" or $"{OldName}.Infrastructure";

        private static bool ReferencesOldAssemblies(string path)
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata) return false;

            var metadata = pe.GetMetadataReader();
            return metadata.AssemblyReferences
                .Any(handle => IsOldAssembly(metadata.GetString(metadata.GetAssemblyReference(handle).Name)));
        }

        private static void UpdateAssembly(string path)
        {
            var temporaryPath = path + ".new";

            // Read from memory so that the file can be replaced afterwards
            using (var module = ModuleDefMD.Load(File.ReadAllBytes(path)))
            {
                foreach (var type in module.GetTypeRefs().Where(t => IsOldAssembly(t.DefinitionAssembly?.Name)).ToList())
                {
                    type.Namespace = Rename(type.Namespace);
                    type.Name = Rename(type.Name);
                }

                foreach (var member in module.GetMemberRefs().Where(m => IsNewType(m.DeclaringType)))
                {
                    member.Name = Rename(member.Name);
                }

                foreach (var reference in module.GetAssemblyRefs().Where(r => IsOldAssembly(r.Name)).ToList())
                {
                    reference.Name = Rename(reference.Name);
                    var current = AppDomain.CurrentDomain.GetAssemblies()
                        .FirstOrDefault(a => a.GetName().Name == reference.Name)?.GetName().Version;
                    if (current != null) reference.Version = current;
                }

                module.Write(temporaryPath);
            }

            File.Move(temporaryPath, path, overwrite: true);
            PublicApi.Instance.LogInfo(ClassName, $"Updated plugin assembly <{path}>");
        }

        private static bool IsNewType(ITypeDefOrRef type) =>
            type?.ScopeType is TypeRef reference && reference.Namespace.StartsWith(NewName);

        private static string Rename(string value) =>
            value.Replace(OldName, NewName, StringComparison.Ordinal)
                .Replace(OldTypeWord, NewTypeWord, StringComparison.Ordinal);
    }
}
