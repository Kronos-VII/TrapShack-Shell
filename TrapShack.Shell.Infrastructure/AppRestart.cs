using System;
using System.Diagnostics;

namespace TrapShack.Shell.Infrastructure
{
    public static class AppRestart
    {
        private const string Argument = "--restarted-from";

        /// <summary>
        /// Starts a new instance and exits. Save settings before.
        /// </summary>
        public static void Restart()
        {
            Process.Start(Constant.ExecutablePath, [Argument, Environment.ProcessId.ToString()])?.Dispose();
            Environment.Exit(0);
        }

        /// <summary>
        /// After a restart, waits for the previous instance to exit, because only one can run at a time.
        /// </summary>
        public static void WaitForPreviousInstance(string[] args)
        {
            if (args.Length != 2 || args[0] != Argument || !int.TryParse(args[1], out var id)) return;

            try
            {
                using var process = Process.GetProcessById(id);
                process.WaitForExit(TimeSpan.FromSeconds(15));
            }
            catch (System.Exception e) when (e is ArgumentException or InvalidOperationException)
            {
                // It has already exited
            }
        }
    }
}
