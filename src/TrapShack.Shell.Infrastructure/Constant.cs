using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace TrapShack.Shell.Infrastructure
{
    public static class Constant
    {
        public const string TrapShackShell = "TrapShack.Shell";
        public const string TrapShackShellFullName = "TrapShack Shell";
        public const string Plugins = "Plugins";
        public const string PluginMetadataFileName = "plugin.json";

        public const string ApplicationFileName = TrapShackShell + ".exe";

        private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
        public static readonly string ProgramDirectory = Directory.GetParent(Assembly.Location.NonNull()).ToString();
        public static readonly string ExecutablePath = Path.Combine(ProgramDirectory, TrapShackShell + ".exe");
        public static readonly string ApplicationDirectory = Directory.GetParent(ProgramDirectory).ToString();
        public static readonly string RootDirectory = Directory.GetParent(ApplicationDirectory).ToString();
        
        /// <summary>
        /// Whether this copy was set up by the installer, which puts the program in a folder that updates replace.
        /// </summary>
        public static readonly bool IsInstalled = File.Exists(Path.Combine(ProgramDirectory, "sq.version"));

        public static readonly string PreinstalledDirectory = Path.Combine(ProgramDirectory, Plugins);
        public static readonly string Version = FileVersionInfo.GetVersionInfo(Assembly.Location.NonNull()).ProductVersion;
        public static readonly string Dev = "Dev";

        public static readonly int ThumbnailSize = 64;
        private static readonly string ImagesDirectory = Path.Combine(ProgramDirectory, "Images");
        public static readonly string DefaultIcon = Path.Combine(ImagesDirectory, "app.png");
        public static readonly string ErrorIcon = Path.Combine(ImagesDirectory, "app_error.png");
        public static readonly string MissingImgIcon = Path.Combine(ImagesDirectory, "app_missing_img.png");
        public static readonly string LoadingImgIcon = Path.Combine(ImagesDirectory, "loading.png");
        public static readonly string HistoryIcon = Path.Combine(ImagesDirectory, "history.png");
        public static readonly string SettingsIcon = Path.Combine(ImagesDirectory, "settings.png");
        public static readonly string FolderIcon = Path.Combine(ImagesDirectory, "folder.png");
        public static readonly string DeleteIcon = Path.Combine(ImagesDirectory, "delete.png");

        public static string PythonPath;
        public static string NodePath;

        public static readonly string QueryTextBoxIconImagePath = $"{ProgramDirectory}\\Images\\mainsearch.svg";

        public const string DefaultTheme = "TrapShack";
        public const string DefaultAccentColor = "#E50920";

        public const string Light = "Light";
        public const string Dark = "Dark";
        public const string System = "System";

        public const string Themes = "Themes";
        public const string Settings = "Settings";
        public const string Logs = "Logs";
        public const string Cache = "Cache";

        /// <summary>
        /// GitHub repository that releases are published to, as "owner/name".
        /// While this is empty, update checks, release notes and issue links stay off.
        /// Only set it to a repository you control: the app installs updates from it.
        /// </summary>
        public const string GitHubRepository = "Kronos-VII/TrapShack-Shell";

        /// <summary>
        /// Home page of the app. The link is hidden while this is empty.
        /// </summary>
        public const string Website = "";

        public static bool HasGitHubRepository => GitHubRepository.Length > 0;
        public static string GitHub => HasGitHubRepository ? $"https://github.com/{GitHubRepository}" : string.Empty;
        public static string IssuesUrl => HasGitHubRepository ? $"{GitHub}/issues" : string.Empty;

        /// <summary>
        /// Version of the plugin API this app provides. Plugins state the minimum version they need against this, not the app version.
        /// </summary>
        public const string PluginApiVersion = "2.1.4";

        public const string SystemLanguageCode = "system";
    }
}
