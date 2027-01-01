using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using TrapShack.Shell.Infrastructure;

namespace TrapShack.Shell.Helper;

/// <summary>
/// Uses as few resources as possible while no window is open, such as during a game.
/// </summary>
public static class BackgroundMode
{
    // Long enough not to get in the way of someone who opens the search window again right away
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(8);

    private static DispatcherTimer _timer;

    /// <summary>
    /// Call on the UI thread when the main window was hidden.
    /// </summary>
    public static void EnterSoon()
    {
        if (_timer == null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = Delay };
            _timer.Tick += (_, _) => TryEnter();
        }

        _timer.Stop();
        _timer.Start();
    }

    /// <summary>
    /// Call on the UI thread before the main window is shown.
    /// </summary>
    public static void Leave()
    {
        _timer?.Stop();
        Win32Helper.SetEfficiencyMode(false);
    }

    private static void TryEnter()
    {
        // Settings or another window is still open, so look again later
        if (Application.Current.Windows.Cast<Window>().Any(w => w.IsVisible)) return;

        _timer.Stop();
        // Closed windows are only released by the finalizers, so their memory is free the second time
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        Win32Helper.SetEfficiencyMode(true);
        Win32Helper.ReleaseUnusedMemory();
    }
}
