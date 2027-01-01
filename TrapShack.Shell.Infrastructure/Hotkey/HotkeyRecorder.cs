using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace TrapShack.Shell.Infrastructure.Hotkey;

/// <summary>
/// Turns key presses into a hotkey. The hotkey is complete when a key other than a modifier is pressed.
/// </summary>
/// <param name="allowWinKey">Also accept the Windows key on its own, which completes when it is released.</param>
public sealed class HotkeyRecorder(bool allowWinKey)
{
    private readonly HashSet<Key> _heldModifiers = [];

    /// <summary>
    /// The modifiers held so far.
    /// </summary>
    public HotkeyModel Held => CreateHotkey(Key.None);

    /// <returns>The hotkey if this key completes it.</returns>
    public HotkeyModel? KeyDown(Key key)
    {
        if (IsModifier(key))
        {
            _heldModifiers.Add(key);
            return null;
        }

        return CreateHotkey(key);
    }

    /// <returns>The hotkey if releasing this key completes it.</returns>
    public HotkeyModel? KeyUp(Key key)
    {
        if (!_heldModifiers.Remove(key) || !allowWinKey || key is not (Key.LWin or Key.RWin)) return null;

        // ChefKeys presses Alt when the Windows key is released, so Alt doesn't count here
        return _heldModifiers.All(k => k is Key.LeftAlt) ? new HotkeyModel(key.ToString()) : null;
    }

    private HotkeyModel CreateHotkey(Key key) => new(
        IsHeld(Key.LeftAlt, Key.RightAlt),
        IsHeld(Key.LeftShift, Key.RightShift),
        IsHeld(Key.LWin, Key.RWin),
        IsHeld(Key.LeftCtrl, Key.RightCtrl),
        key);

    private bool IsHeld(Key left, Key right) => _heldModifiers.Contains(left) || _heldModifiers.Contains(right);

    private static bool IsModifier(Key key) => key
        is Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift
        or Key.LeftCtrl or Key.RightCtrl
        or Key.LWin or Key.RWin;
}
