using TrapShack.Shell.Plugin.PluginsManager.ViewModels;

namespace TrapShack.Shell.Plugin.PluginsManager.Views
{
    /// <summary>
    /// Interaction logic for PluginsManagerSettings.xaml
    /// </summary>
    public partial class PluginsManagerSettings
    {
        internal PluginsManagerSettings(SettingsViewModel viewModel)
        {
            InitializeComponent();

            DataContext = viewModel;
        }
    }
}
