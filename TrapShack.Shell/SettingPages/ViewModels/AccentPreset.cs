using System.Windows.Media;
using TrapShack.Shell.Infrastructure;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.SettingPages.ViewModels;

/// <summary>
/// A ready-made accent color on the Appearance page.
/// </summary>
public class AccentPreset : BaseModel
{
    public AccentPreset(string code)
    {
        Code = code;
        Color = ColorCode.TryParse(code, out var color) ? color : Colors.Red;
        Brush = new SolidColorBrush(Color);
        Brush.Freeze();
    }

    public string Code { get; }

    public Color Color { get; }

    public SolidColorBrush Brush { get; }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
        }
    }
}
