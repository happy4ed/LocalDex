using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace DexManager.Services
{
    /// <summary>
    /// Final safety net for helper executables shipped with LocalDex.
    /// Normal service shutdown still owns the primary process lifecycle; this
    /// class removes detached ADB servers and any orphaned bundled helpers after
    /// the WinForms message loop has ended.
    /// </summary>
    public sealed class BundledProcessCleanupService
    {
        private const int ExitWaitMs = 1500;
        private const int SweepCount = 2;
        private readonly object _sync = new object();
        private readonly List<string> _executablePaths =
            new List<string>();
        private readonly LogService _logService;

        public BundledProcessCleanupService(LogService logService)
        {
            _logService = logService ??
                throw new ArgumentNullException("logService");
        }

        public void AddExecutablePath(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath)) return;

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(executablePath);
            }
            catch
            {
                return;
            }

            lock (_sync)
            {
                foreach (var existing in _executablePaths)
                {
                    if (string.Equals(
                        existing,
                        fullPath,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
                _executablePaths.Add(fullPath);
            }
        }

        /// <summary>
        /// Ends scrcpy, ADB and proxy processes left by an earlier run. Only
        /// executables inside the application folder match, so tools at a
        /// path chosen by the user are never touched. Call it only while
        /// holding the single-instance lock and before ADB is used.
        /// </summary>
        public int TerminateLeftoversFromEarlierRun(string applicationFolder)
        {
            if (string.IsNullOrWhiteSpace(applicationFolder)) return 0;
            var root = Path.GetFullPath(applicationFolder).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var terminated = 0;
            // scrcpy first, so that it cannot start another helper.
            foreach (var name in new[] { "scrcpy", "LocalDexAdbProxy", "adb" })
            {
                foreach (var process in Process.GetProcessesByName(name))
                {
                    using (process)
                    {
                        try
                        {
                            var path = process.MainModule == null
                                ? null
                                : process.MainModule.FileName;
                            if (string.IsNullOrWhiteSpace(path) ||
                                !Path.GetFullPath(path).StartsWith(
                                    root,
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                            process.Kill();
                            process.WaitForExit(ExitWaitMs);
                            terminated++;
                        }
                        catch
                        {
                            // It may have exited, or belong to another user.
                        }
                    }
                }
            }
            if (terminated > 0)
            {
                _logService.Info(LocalizationService.Format(
                    "Log.Process.StartupLeftoversTerminated",
                    terminated));
            }
            return terminated;
        }

        /// <summary>
        /// Ends scrcpy, proxy and ADB processes of this application folder
        /// after Windows has confirmed the shutdown. It starts nothing, never
        /// throws and stays inside the time limit.
        /// </summary>
        public int TerminateForWindowsShutdown(
            string applicationFolder,
            int timeLimitMs)
        {
            if (string.IsNullOrWhiteSpace(applicationFolder)) return 0;
            var watch = Stopwatch.StartNew();
            var ended = new List<Process>();
            try
            {
                var root = Path.GetFullPath(applicationFolder).TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar) +
                    Path.DirectorySeparatorChar;
                // scrcpy first, so that it cannot start another helper.
                foreach (var name in
                    new[] { "scrcpy", "LocalDexAdbProxy", "adb" })
                {
                    foreach (var process in Process.GetProcessesByName(name))
                    {
                        var killed = false;
                        try
                        {
                            var path = watch.ElapsedMilliseconds >= timeLimitMs
                                ? null
                                : (process.MainModule == null
                                ? null
                                : process.MainModule.FileName);
                            if (!string.IsNullOrWhiteSpace(path) &&
                                Path.GetFullPath(path).StartsWith(
                                    root,
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                process.Kill();
                                killed = true;
                            }
                        }
                        catch
                        {
                            // It may have exited, or belong to another user.
                        }
                        if (killed) ended.Add(process);
                        else process.Dispose();
                    }
                }
                foreach (var process in ended)
                {
                    var left = timeLimitMs - (int)watch.ElapsedMilliseconds;
                    if (left <= 0) break;
                    try { process.WaitForExit(left); }
                    catch { }
                }
            }
            catch
            {
                // Windows ends whatever is left. Never delay the shutdown.
            }
            foreach (var process in ended) process.Dispose();
            return ended.Count;
        }

        public int TerminateRemainingProcesses()
        {
            string[] paths;
            lock (_sync) paths = _executablePaths.ToArray();

            var terminatedProcessIds = new HashSet<int>();
            for (var sweep = 0; sweep < SweepCount; sweep++)
            {
                foreach (var path in paths)
                    TerminateProcessesAtPath(path, terminatedProcessIds);
            }

            if (terminatedProcessIds.Count > 0)
            {
                _logService.Info(LocalizationService.Format(
                    "Log.Process.FinalSweepTerminated",
                    terminatedProcessIds.Count));
            }
            return terminatedProcessIds.Count;
        }

        private static void TerminateProcessesAtPath(
            string expectedPath,
            ISet<int> terminatedProcessIds)
        {
            var processName = Path.GetFileNameWithoutExtension(expectedPath);
            if (string.IsNullOrWhiteSpace(processName)) return;

            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(processName);
            }
            catch
            {
                return;
            }

            int currentProcessId;
            using (var currentProcess = Process.GetCurrentProcess())
                currentProcessId = currentProcess.Id;
            foreach (var process in processes)
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == currentProcessId ||
                            process.HasExited)
                        {
                            continue;
                        }

                        var module = process.MainModule;
                        var actualPath = module == null
                            ? null
                            : module.FileName;
                        if (string.IsNullOrWhiteSpace(actualPath)) continue;

                        actualPath = Path.GetFullPath(actualPath);
                        if (!string.Equals(
                            actualPath,
                            expectedPath,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var processId = process.Id;
                        process.Kill();
                        try { process.WaitForExit(ExitWaitMs); }
                        catch { }
                        terminatedProcessIds.Add(processId);
                    }
                    catch
                    {
                        // The process may exit between enumeration and path
                        // inspection. Application shutdown must still finish.
                    }
                }
            }
        }
    }
}
