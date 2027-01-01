using System.IO;
using System.Threading.Tasks;
using TrapShack.Shell.Infrastructure.Logger;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.SharedCommands;

namespace TrapShack.Shell.Infrastructure.Storage
{
    // Expose ISaveable interface in derived class to make sure we are calling the new version of Save method
    public class PluginBinaryStorage<T> : BinaryStorage<T>, ISavable where T : new()
    {
        private static readonly string ClassName = "PluginBinaryStorage";

        public PluginBinaryStorage(string cacheName, string cacheDirectory)
        {
            DirectoryPath = cacheDirectory;
            FilesFolders.ValidateDirectory(DirectoryPath);

            FilePath = Path.Combine(DirectoryPath, $"{cacheName}{FileSuffix}");
        }

        public new void Save()
        {
            try
            {
                base.Save();
            }
            catch (System.Exception e)
            {
                Log.Exception(ClassName, $"Failed to save plugin caches to path: {FilePath}", e);
            }
        }

        public new async Task SaveAsync()
        {
            try
            {
                await base.SaveAsync();
            }
            catch (System.Exception e)
            {
                Log.Exception(ClassName, $"Failed to save plugin caches to path: {FilePath}", e);
            }
        }
    }
}
