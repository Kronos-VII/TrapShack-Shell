using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using ChefKeys;
using CommunityToolkit.Mvvm.DependencyInjection;
using TrapShack.Shell.Helper;
using TrapShack.Shell.Infrastructure.Hotkey;
using TrapShack.Shell.Infrastructure.UserSettings;

#nullable enable

namespace TrapShack.Shell;

/// <summary>
/// Shows a hotkey and records a new one in place: click it, press the keys, done.
/// </summary>
public partial class HotkeyControl
{
    private static readonly Settings _settings = Ioc.Default.GetRequiredService<Settings>();

    private HotkeyRecorder? _recorder;
    private HotkeyModel _pendingHotkey;
    private RegisteredHotkeyData? _pendingConflict;

    public static readonly DependencyProperty HotkeyProperty = DependencyProperty.Register(
        nameof(Hotkey), typeof(string), typeof(HotkeyControl),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((HotkeyControl)d).ShowHotkey()));

    public string Hotkey
    {
        get => (string)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    public static readonly DependencyProperty IsRecordingProperty = DependencyProperty.Register(
        nameof(IsRecording), typeof(bool), typeof(HotkeyControl), new PropertyMetadata(false));

    public bool IsRecording
    {
        get => (bool)GetValue(IsRecordingProperty);
        private set => SetValue(IsRecordingProperty, value);
    }

    public string DefaultHotkey { get; set; } = string.Empty;

    /// <summary>
    /// The hotkey works everywhere in Windows, so it must not take over a key that is needed for typing.
    /// </summary>
    public bool IsGlobal { get; set; }

    /// <summary>
    /// The Windows key on its own can be used.
    /// </summary>
    public bool AllowWinKey { get; set; }

    public HotkeyControl()
    {
        InitializeComponent();
        Loaded += (_, _) => ShowHotkey();
        Unloaded += (_, _) => StopRecording();
    }

    private void OnRecordClick(object sender, RoutedEventArgs e)
    {
        if (IsRecording)
        {
            StopRecording();
            return;
        }

        HideMessage();
        RecordButton.Focus();
        _recorder = new HotkeyRecorder(AllowWinKey);
        IsRecording = true;

        // Registered hotkeys would run instead of reaching this control
        HotKeyMapper.Suspend();
        if (AllowWinKey)
        {
            ChefKeysManager.StartMenuEnableBlocking = true;
            ChefKeysManager.Start();
        }

        ShowKeys(_recorder.Held);
    }

    private void StopRecording()
    {
        if (!IsRecording) return;

        _recorder = null;
        IsRecording = false;
        if (AllowWinKey)
        {
            ChefKeysManager.StartMenuEnableBlocking = false;
            ChefKeysManager.Stop();
        }

        HotKeyMapper.Resume();
        ShowHotkey();
    }

    private void OnRecordLostFocus(object sender, KeyboardFocusChangedEventArgs e) => StopRecording();

    private void OnRecordKeyDown(object sender, KeyEventArgs e)
    {
        if (_recorder == null) return;

        e.Handled = true;
        var key = GetKey(e);
        if (key == Key.Escape && _recorder.Held == default)
        {
            StopRecording();
            return;
        }

        OnRecorded(_recorder.KeyDown(key));
    }

    private void OnRecordKeyUp(object sender, KeyEventArgs e)
    {
        if (_recorder == null) return;

        e.Handled = true;
        OnRecorded(_recorder.KeyUp(GetKey(e)));
    }

    private static Key GetKey(KeyEventArgs e) => e.Key switch
    {
        Key.System => e.SystemKey,
        Key.ImeProcessed => e.ImeProcessedKey,
        Key.DeadCharProcessed => e.DeadCharProcessedKey,
        _ => e.Key
    };

    private void OnRecorded(HotkeyModel? hotkey)
    {
        if (hotkey is { } complete)
        {
            TrySetHotkey(complete);
        }
        else if (_recorder != null)
        {
            ShowKeys(_recorder.Held);
        }
    }

    private void OnResetClick(object sender, RoutedEventArgs e) => TrySetHotkey(new HotkeyModel(DefaultHotkey));

    private void OnClearClick(object sender, RoutedEventArgs e) => SetHotkey(default);

    private void TrySetHotkey(HotkeyModel hotkey)
    {
        HideMessage();
        if (hotkey == default || hotkey == new HotkeyModel(Hotkey))
        {
            SetHotkey(hotkey);
            return;
        }

        if (_settings.RegisteredHotkeys.FirstOrDefault(x => x.Hotkey == hotkey) is { } conflict)
        {
            StopRecording();
            var description = string.Format(
                App.API.GetTranslation(conflict.DescriptionResourceKey), conflict.DescriptionFormatVariables);
            if (conflict.RemoveHotkey == null)
            {
                ShowMessage(Localize.hotkeyUnavailableUneditable(description));
                return;
            }

            _pendingHotkey = hotkey;
            _pendingConflict = conflict;
            ShowKeys(hotkey);
            ShowMessage(Localize.hotkeyUnavailableEditable(description), canOverwrite: true);
            return;
        }

        var error = GetError(hotkey);
        if (error != null)
        {
            StopRecording();
            ShowMessage(error);
            return;
        }

        SetHotkey(hotkey);
    }

    private string? GetError(HotkeyModel hotkey)
    {
        if (AllowWinKey && hotkey.CharKey is Key.LWin or Key.RWin) return null;
        if (IsGlobal && !hotkey.IsSafeGlobally) return Localize.hotkeyNeedsModifier();
        if (!hotkey.Validate(true)) return Localize.hotkeyUnavailable();

        // Another program may own the hotkey. The ones of this app are suspended so that they don't count.
        HotKeyMapper.Suspend();
        try
        {
            return HotKeyMapper.CheckAvailability(hotkey) ? null : Localize.hotkeyUnavailable();
        }
        finally
        {
            if (!IsRecording) HotKeyMapper.Resume();
        }
    }

    private void SetHotkey(HotkeyModel hotkey)
    {
        HideMessage();
        HotKeyMapper.Suspend();
        SetCurrentValue(HotkeyProperty, hotkey.ToString());
        if (IsRecording) StopRecording();
        else HotKeyMapper.Resume();
        ShowHotkey();
        _settings.Save();
    }

    private void OnOverwriteClick(object sender, RoutedEventArgs e)
    {
        HotKeyMapper.Suspend();
        _pendingConflict?.RemoveHotkey?.Invoke();
        SetHotkey(_pendingHotkey);
    }

    private void OnCancelOverwriteClick(object sender, RoutedEventArgs e)
    {
        HideMessage();
        ShowHotkey();
    }

    private void ShowHotkey()
    {
        if (IsRecording) return;

        var hotkey = new HotkeyModel(Hotkey);
        ShowKeys(hotkey);
        ResetButton.Visibility = Show(hotkey != new HotkeyModel(DefaultHotkey));
        // Keeps its space so that the boxes stay in line
        ClearButton.Visibility = hotkey != default ? Visibility.Visible : Visibility.Hidden;
    }

    private void ShowKeys(HotkeyModel hotkey)
    {
        var keys = hotkey.GetKeyNames().ToList();
        KeyList.ItemsSource = keys;
        AutomationProperties.SetName(RecordButton, keys.Count > 0 ? string.Join(" + ", keys) : Localize.none());
        Hint.Text = IsRecording ? Localize.hotkeyPressKeys() : Localize.none();
        Hint.Visibility = Show(keys.Count == 0);
    }

    private void ShowMessage(string text, bool canOverwrite = false)
    {
        Message.Text = text;
        OverwritePanel.Visibility = Show(canOverwrite);
        MessagePanel.Visibility = Visibility.Visible;
    }

    private void HideMessage()
    {
        _pendingConflict = null;
        MessagePanel.Visibility = Visibility.Collapsed;
    }

    private static Visibility Show(bool show) => show ? Visibility.Visible : Visibility.Collapsed;
}
