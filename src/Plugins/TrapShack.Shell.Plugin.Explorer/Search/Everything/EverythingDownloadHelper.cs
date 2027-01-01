using TrapShack.Shell.Plugin.SharedCommands;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace TrapShack.Shell.Plugin.Explorer.Search.Everything;

public static class EverythingDownloadHelper
{
    // The checksum is published at https://www.voidtools.com/Everything-1.4.1.1032.sha256
    private const string InstallerUrl = "https://www.voidtools.com/Everything-1.4.1.1032.x64-Setup.exe";
    private const string InstallerChecksum = "c42efad041d4c0bb4d4ac97ae7cbe89f153ec1fe078772392e749c7f5d5282d3";

    public static async Task<string> PromptDownloadIfNotInstallAsync(string installedLocation, IPublicAPI api)
    {
        if (!string.IsNullOrEmpty(installedLocation) && installedLocation.FileExists())
            return installedLocation;

        installedLocation = GetInstalledPath();

        if (string.IsNullOrEmpty(installedLocation))
        {
            if (api.ShowMsgBox(
                Localize.trapshackshell_plugin_everything_installing_select(Environment.NewLine),
                Localize.trapshackshell_plugin_everything_installing_title(),
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var dlg = new System.Windows.Forms.OpenFileDialog
                {
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                };

                var result = dlg.ShowDialog();
                if (result == System.Windows.Forms.DialogResult.OK && !string.IsNullOrEmpty(dlg.FileName))
                    installedLocation = dlg.FileName;
            }
        }

        if (!string.IsNullOrEmpty(installedLocation))
        {
            return installedLocation;
        }

        api.ShowMsg(Localize.trapshackshell_plugin_everything_installing_title(),
            Localize.trapshackshell_plugin_everything_installing_subtitle(), "", useMainWindowAsOwner: false);

        await VerifiedDownload.DownloadAsync(api, InstallerUrl, InstallerChecksum, async path =>
        {
            // Started through the shell so that Windows can ask for administrator rights
            using var installer = Process.Start(new ProcessStartInfo(path, "/S") { UseShellExecute = true });
            await installer.WaitForExitAsync().ConfigureAwait(false);
        }).ConfigureAwait(false);

        api.ShowMsg(Localize.trapshackshell_plugin_everything_installing_title(),
            Localize.trapshackshell_plugin_everything_installationsuccess_subtitle(), "", useMainWindowAsOwner: false);

        installedLocation = "C:\\Program Files\\Everything\\Everything.exe";

        FilesFolders.OpenPath(installedLocation, (string str) => api.ShowMsgBox(str));

        return installedLocation;

    }

    internal static string GetInstalledPath()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
        if (key is not null)
        {
            foreach (var subKey in key.GetSubKeyNames().Select(keyName => key.OpenSubKey(keyName)))
            {
                if (subKey?.GetValue("DisplayName") is not string displayName || !displayName.Contains("Everything"))
                {
                    continue;
                }
                if (subKey.GetValue("UninstallString") is not string uninstallString)
                {
                    continue;
                }

                if (Path.GetDirectoryName(uninstallString) is not { } uninstallDirectory)
                {
                    continue;
                }
                return Path.Combine(uninstallDirectory, "Everything.exe");
            }
        }

        var scoopInstalledPath = Environment.ExpandEnvironmentVariables(@"%userprofile%\scoop\apps\everything\current\Everything.exe");
        return File.Exists(scoopInstalledPath) ? scoopInstalledPath : string.Empty;
    }
}
