using System.Linq;
using System.Windows.Input;
using NUnit.Framework;
using TrapShack.Shell.Infrastructure.Hotkey;
using TrapShack.Shell.Infrastructure.UserSettings;

namespace TrapShack.Shell.Test;

[TestFixture]
public class HotkeyTest
{
    [Test]
    public void Recorder_CompletesWhenAKeyIsPressedWithModifiers()
    {
        var recorder = new HotkeyRecorder(false);

        Assert.That(recorder.KeyDown(Key.LeftCtrl), Is.Null);
        Assert.That(recorder.KeyDown(Key.RightShift), Is.Null);
        Assert.That(recorder.Held.ToString(), Is.EqualTo("Ctrl + Shift"));
        Assert.That(recorder.KeyDown(Key.K), Is.EqualTo(new HotkeyModel("Ctrl + Shift + K")));
    }

    [Test]
    public void Recorder_ForgetsReleasedModifiers()
    {
        var recorder = new HotkeyRecorder(false);
        recorder.KeyDown(Key.LeftAlt);

        Assert.That(recorder.KeyUp(Key.LeftAlt), Is.Null);
        Assert.That(recorder.KeyDown(Key.F8), Is.EqualTo(new HotkeyModel("F8")));
    }

    [TestCase(true, "LWin")]
    [TestCase(false, null)]
    public void Recorder_AcceptsWinKeyAloneOnlyWhenAllowed(bool allowed, string expected)
    {
        var recorder = new HotkeyRecorder(allowed);
        recorder.KeyDown(Key.LWin);
        // ChefKeys simulates this press to keep the Start menu closed
        recorder.KeyDown(Key.LeftAlt);

        Assert.That(recorder.KeyUp(Key.LWin)?.ToString(), Is.EqualTo(expected));
    }

    [TestCase("Ctrl + D1", "Ctrl|1")]
    [TestCase("Ctrl+1", "Ctrl|1")]
    [TestCase("PageDown", "Page Down")]
    [TestCase("Alt + Return", "Alt|Enter")]
    [TestCase("LWin", "Win")]
    [TestCase("", "")]
    public void KeyNames_AreReadable(string hotkey, string expected)
    {
        Assert.That(string.Join("|", new HotkeyModel(hotkey).GetKeyNames()), Is.EqualTo(expected));
    }

    [Test]
    public void Hotkey_SurvivesSavingAndLoading()
    {
        foreach (var key in new[] { Key.Oem3, Key.OemPlus, Key.Next, Key.D5, Key.NumPad5, Key.Space, Key.OemComma, Key.F24 })
        {
            var hotkey = new HotkeyModel(true, false, false, true, key);
            Assert.That(new HotkeyModel(hotkey.ToString()), Is.EqualTo(hotkey));
        }
    }

    [TestCase("Alt + Space", true)]
    [TestCase("F13", true)]
    [TestCase("Tab", false)]
    [TestCase("Shift + A", false)]
    [TestCase("PageDown", false)]
    public void GlobalHotkeys_MustNotTakeOverTypingKeys(string hotkey, bool expected)
    {
        Assert.That(new HotkeyModel(hotkey).IsSafeGlobally, Is.EqualTo(expected));
    }

    [Test]
    public void DefaultHotkeys_DoNotConflict()
    {
        var conflicts = new Settings().RegisteredHotkeys.GroupBy(x => x.Hotkey).Where(x => x.Count() > 1);

        Assert.That(conflicts.Select(x => x.Key.ToString()), Is.Empty);
    }

    [Test]
    public void ResetHotkeys_RestoresDefaults()
    {
        var settings = new Settings { Hotkey = "F9", SelectNextPageHotkey = "", DialogJumpHotkey = "F7" };

        settings.ResetHotkeys();

        Assert.That(settings.Hotkey, Is.EqualTo("Alt + Space"));
        Assert.That(settings.SelectNextPageHotkey, Is.EqualTo("PageDown"));
        Assert.That(settings.DialogJumpHotkey, Is.EqualTo("Alt + G"));
    }
}
