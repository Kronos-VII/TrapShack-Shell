using System.Windows.Controls;
using TrapShack.Shell.Plugin.ProcessKiller.ViewModels;

namespace TrapShack.Shell.Plugin.ProcessKiller.Views;

public partial class SettingsControl : UserControl
{
    public SettingsControl(SettingsViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;
    }
}
