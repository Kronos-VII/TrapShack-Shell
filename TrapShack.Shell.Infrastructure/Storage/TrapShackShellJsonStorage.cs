using System.IO;
using System.Threading.Tasks;
using TrapShack.Shell.Infrastructure.Logger;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.SharedCommands;

namespace TrapShack.Shell.Infrastructure.Storage
{
    // Expose ISaveable interface in derived class to make sure we are calling the new version of Save method
    public class TrapShackShellJsonStorage<T> : JsonStorage<T>, ISavable where T : new()
    {
        private static readonly string ClassName = "TrapShackShellJsonStorage";

        public TrapShackShellJsonStorage()
        {
            DirectoryPath = Path.Combine(DataLocation.DataDirectory(), DirectoryName);
            FilesFolders.ValidateDirectory(DirectoryPath);

            var filename = typeof(T).Name;
            FilePath = Path.Combine(DirectoryPath, $"{filename}{FileSuffix}");
        }

        public new void Save()
        {
            try
            {
                base.Save();
            }
            catch (System.Exception e)
            {
                Log.Exception(ClassName, $"Failed to save app settings to path: {FilePath}", e);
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
                Log.Exception(ClassName, $"Failed to save app settings to path: {FilePath}", e);
            }
        }
    }
}
