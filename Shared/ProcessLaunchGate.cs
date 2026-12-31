using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace DexManager.Services
{
    /// <summary>
    /// Refuses new helper processes while Windows ends the session. A process
    /// created at that point cannot initialize and Windows reports it in an
    /// error box (0xc0000142) that holds up the shutdown. Every adb or scrcpy
    /// launch goes through here. Closing is reversible, because a shutdown
    /// can still be cancelled after the application has been asked.
    /// </summary>
    public static class ProcessLaunchGate
    {
        private const int SmShuttingDown = 0x2000;
        private const int InFlightWaitMs = 300;
        private static readonly object LaunchSync = new object();
        private static int _closed;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        public static bool IsClosed
        {
            get { return Volatile.Read(ref _closed) != 0 || IsSessionEnding(); }
        }

        public static void Close()
        {
            Volatile.Write(ref _closed, 1);
            // Let a launch that already passed the check finish, so that a
            // following cleanup can see its process. Never wait for long.
            if (Monitor.TryEnter(LaunchSync, InFlightWaitMs))
                Monitor.Exit(LaunchSync);
        }

        public static void Open()
        {
            Volatile.Write(ref _closed, 0);
        }

        public static void Start(Process process)
        {
            if (process == null) throw new ArgumentNullException("process");
            lock (LaunchSync)
            {
                if (IsClosed) throw new OperationCanceledException();
                process.Start();
            }
        }

        public static Process Start(ProcessStartInfo startInfo)
        {
            var process = new Process { StartInfo = startInfo };
            try
            {
                Start(process);
                return process;
            }
            catch
            {
                process.Dispose();
                throw;
            }
        }

        // Windows asks applications one after another. This is already true
        // while other applications are being asked.
        private static bool IsSessionEnding()
        {
            return Environment.OSVersion.Platform == PlatformID.Win32NT &&
                GetSystemMetrics(SmShuttingDown) != 0;
        }
    }
}
