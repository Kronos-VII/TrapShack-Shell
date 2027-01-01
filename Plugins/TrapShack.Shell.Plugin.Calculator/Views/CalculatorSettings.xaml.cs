using System.Windows.Controls;
using TrapShack.Shell.Plugin.Calculator.ViewModels;

namespace TrapShack.Shell.Plugin.Calculator.Views;

public partial class CalculatorSettings : UserControl
{
    public CalculatorSettings(SettingsViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}
