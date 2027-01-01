using System.Windows.Controls;

namespace TrapShack.Shell.Plugin.Games;

public partial class SettingsControl : UserControl
{
    public SettingsControl(Settings settings)
    {
        InitializeComponent();
        DataContext = settings;
    }
}
