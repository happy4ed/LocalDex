using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace DexManager.Services
{
    /// <summary>Decides how long scrcpy may take to close by itself.</summary>
    public static class ScrcpyStopPolicy
    {
        // scrcpy waits up to one second for its server and then ends its own
        // adb shell. Killing it earlier leaves that adb shell behind.
        public const int GracefulStopWaitMs = 2500;
        // Time given to helper processes to end after scrcpy has ended.
        public const int ChildExitGraceMs = 1500;
        public const int OutputDrainWaitMs = 2000;

        // CloseMainWindow returns false when the user already closed the
        // window. scrcpy is then still cleaning up, so it needs the same time.
        public static bool ShouldWaitForNaturalExit(
            bool closeRequested,
            bool hadWindow)
        {
            return closeRequested || hadWindow;
        }
    }

    /// <summary>
    /// Follows the helper processes of the scrcpy processes started by one
    /// service: the direct adb or LocalDexAdbProxy children, and the direct
    /// adb children of that proxy. It never looks below an adb process,
    /// because the shared ADB daemon is started there.
    /// </summary>
    public sealed class ScrcpyChildRegistry
    {
        private readonly ConditionalWeakTable<Process, ScrcpyChildProcesses>
            _tracked =
                new ConditionalWeakTable<Process, ScrcpyChildProcesses>();
        private readonly string _proxyPath;
        private readonly string[] _adbPaths;
        private readonly LogService _logService;

        public ScrcpyChildRegistry(
            string scrcpyPath,
            string adbPath,
            string proxyPath,
            LogService logService)
        {
            _logService = logService;
            _proxyPath = proxyPath;
            _adbPaths = new[]
            {
                adbPath,
                string.IsNullOrWhiteSpace(scrcpyPath)
                    ? null
                    : Path.Combine(
                        Path.GetDirectoryName(scrcpyPath) ?? string.Empty,
                        "adb.exe")
            };
        }

        // Call right after Process.Start and before BeginOutputReadLine.
        public void Track(Process scrcpy)
        {
            if (scrcpy == null) return;
            try
            {
                _tracked.Remove(scrcpy);
                _tracked.Add(
                    scrcpy,
                    new ScrcpyChildProcesses(scrcpy, _adbPaths, _proxyPath));
            }
            catch (Exception ex)
            {
                Warn(ex);
            }
        }

        public void Capture(Process scrcpy)
        {
            ScrcpyChildProcesses children;
            if (scrcpy == null || !_tracked.TryGetValue(scrcpy, out children))
                return;
            try { children.Capture(); }
            catch (Exception ex) { Warn(ex); }
        }

        // Call after scrcpy has ended and before disposing its Process.
        public int CleanUp(Process scrcpy)
        {
            ScrcpyChildProcesses children;
            if (scrcpy == null || !_tracked.TryGetValue(scrcpy, out children))
                return 0;
            _tracked.Remove(scrcpy);
            using (children)
            {
                try
                {
                    var count = children.TerminateRemaining(
                        ScrcpyStopPolicy.ChildExitGraceMs);
                    if (count > 0 && _logService != null)
                    {
                        _logService.Info(LocalizationService.Format(
                            "Log.Process.ScrcpyChildrenTerminated",
                            count));
                    }
                    children.WaitForOutputEnd(
                        ScrcpyStopPolicy.OutputDrainWaitMs);
                    return count;
                }
                catch (Exception ex)
                {
                    Warn(ex);
                    return 0;
                }
            }
        }

        private void Warn(Exception ex)
        {
            if (_logService != null)
                _logService.Warning(
                    "[scrcpy] Helper process cleanup failed: " + ex.Message);
        }
    }

    public sealed class ScrcpyChildProcesses : IDisposable
    {
        private readonly object _sync = new object();
        private readonly ProcessIdentity _root;
        private readonly string _proxyPath;
        private readonly HashSet<string> _adbPaths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, ProcessIdentity> _children =
            new Dictionary<int, ProcessIdentity>();
        private readonly ManualResetEvent _outputEnded;
        private readonly ManualResetEvent _errorEnded;
        private bool _disposed;

        public ScrcpyChildProcesses(
            Process scrcpy,
            IEnumerable<string> adbPaths,
            string proxyPath)
        {
            if (scrcpy == null) throw new ArgumentNullException("scrcpy");
            _proxyPath = Normalize(proxyPath);
            foreach (var path in adbPaths ?? new string[0])
            {
                var normalized = Normalize(path);
                if (normalized.Length > 0) _adbPaths.Add(normalized);
            }

            if (scrcpy.StartInfo.RedirectStandardOutput)
            {
                _outputEnded = new ManualResetEvent(false);
                scrcpy.OutputDataReceived += delegate(
                    object sender,
                    DataReceivedEventArgs e)
                {
                    if (e.Data == null) Signal(_outputEnded);
                };
            }
            if (scrcpy.StartInfo.RedirectStandardError)
            {
                _errorEnded = new ManualResetEvent(false);
                scrcpy.ErrorDataReceived += delegate(
                    object sender,
                    DataReceivedEventArgs e)
                {
                    if (e.Data == null) Signal(_errorEnded);
                };
            }

            // Every identity keeps an open handle, so Windows cannot give its
            // process ID to another process while it is followed.
            if (ProcessIdentity.IsSupported)
                _root = ProcessIdentity.Open(scrcpy.Id);
        }

        public void Capture()
        {
            lock (_sync)
            {
                if (_disposed || _root == null) return;
                var entries = ProcessIdentity.GetParentMap();
                foreach (var entry in entries)
                {
                    if (entry.Value == _root.Id) AddChild(entry.Key, _root, true);
                }

                var proxies = new List<ProcessIdentity>();
                foreach (var child in _children.Values)
                    if (IsProxy(child)) proxies.Add(child);
                foreach (var proxy in proxies)
                {
                    foreach (var entry in entries)
                    {
                        if (entry.Value == proxy.Id)
                            AddChild(entry.Key, proxy, false);
                    }
                }
            }
        }

        // Returns how many helpers had to be ended.
        public int TerminateRemaining(int graceMs)
        {
            var watch = Stopwatch.StartNew();
            while (true)
            {
                Capture();
                if (!HasRunningChild()) return 0;
                if (watch.ElapsedMilliseconds >= graceMs) break;
                Thread.Sleep(50);
            }

            var terminated = 0;
            // A proxy may start its adb between two looks.
            for (var pass = 0; pass < 2; pass++)
            {
                Capture();
                lock (_sync)
                {
                    foreach (var child in _children.Values)
                    {
                        if (child.IsRunning && child.Terminate(1000))
                            terminated++;
                    }
                }
            }
            return terminated;
        }

        // WaitForExit() without a time limit also waits for the end of the
        // output, which never comes while another process holds the pipe.
        public bool WaitForOutputEnd(int timeoutMs)
        {
            var watch = Stopwatch.StartNew();
            if (_outputEnded != null && !_outputEnded.WaitOne(timeoutMs))
                return false;
            var left = Math.Max(0, timeoutMs - (int)watch.ElapsedMilliseconds);
            return _errorEnded == null || _errorEnded.WaitOne(left);
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _disposed = true;
                foreach (var child in _children.Values) child.Dispose();
                _children.Clear();
                if (_root != null) _root.Dispose();
            }
            if (_outputEnded != null) _outputEnded.Dispose();
            if (_errorEnded != null) _errorEnded.Dispose();
        }

        private bool HasRunningChild()
        {
            lock (_sync)
            {
                foreach (var child in _children.Values)
                    if (child.IsRunning) return true;
                return false;
            }
        }

        private void AddChild(int id, ProcessIdentity parent, bool allowProxy)
        {
            if (_children.ContainsKey(id)) return;
            var child = ProcessIdentity.Open(id);
            if (child == null) return;
            // An older process cannot be a child: its recorded parent ID
            // belonged to an earlier process.
            if (child.CreatedAt >= parent.CreatedAt &&
                (_adbPaths.Contains(child.Path) ||
                    (allowProxy && IsProxy(child))))
            {
                _children.Add(id, child);
                return;
            }
            child.Dispose();
        }

        private bool IsProxy(ProcessIdentity process)
        {
            return _proxyPath.Length > 0 && string.Equals(
                process.Path,
                _proxyPath,
                StringComparison.OrdinalIgnoreCase);
        }

        private static void Signal(ManualResetEvent signal)
        {
            try { signal.Set(); }
            catch (ObjectDisposedException) { }
        }

        private static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            try { return Path.GetFullPath(path); }
            catch { return string.Empty; }
        }
    }

    internal sealed class ProcessIdentity : IDisposable
    {
        private const uint TerminateAccess = 0x0001;
        private const uint SynchronizeAccess = 0x00100000;
        private const uint QueryLimitedInformation = 0x1000;
        private const uint WaitTimeout = 0x102;
        private const uint SnapshotProcesses = 0x2;
        private IntPtr _handle;

        private ProcessIdentity(int id, IntPtr handle, long created, string path)
        {
            Id = id;
            _handle = handle;
            CreatedAt = created;
            Path = path;
        }

        internal int Id { get; private set; }
        internal long CreatedAt { get; private set; }
        internal string Path { get; private set; }

        internal static bool IsSupported
        {
            get
            {
                return Environment.OSVersion.Platform == PlatformID.Win32NT;
            }
        }

        internal bool IsRunning
        {
            get
            {
                return _handle != IntPtr.Zero &&
                    WaitForSingleObject(_handle, 0) == WaitTimeout;
            }
        }

        internal static ProcessIdentity Open(int id)
        {
            var handle = OpenProcess(
                TerminateAccess | SynchronizeAccess | QueryLimitedInformation,
                false,
                (uint)id);
            if (handle == IntPtr.Zero) return null;
            long created;
            long exited;
            long kernel;
            long user;
            var path = new StringBuilder(32768);
            var length = (uint)path.Capacity;
            if (!GetProcessTimes(
                    handle, out created, out exited, out kernel, out user) ||
                !QueryFullProcessImageName(handle, 0, path, ref length))
            {
                // The path of a process that has just ended is unavailable.
                // Its creation time is enough to use it as a parent.
                path.Length = 0;
                if (created == 0)
                {
                    CloseHandle(handle);
                    return null;
                }
            }
            return new ProcessIdentity(id, handle, created, path.ToString());
        }

        internal bool Terminate(int waitMs)
        {
            return TerminateProcess(_handle, 1) &&
                WaitForSingleObject(_handle, (uint)waitMs) != WaitTimeout;
        }

        // Process ID to parent process ID.
        internal static Dictionary<int, int> GetParentMap()
        {
            var result = new Dictionary<int, int>();
            var snapshot = CreateToolhelp32Snapshot(SnapshotProcesses, 0);
            if (snapshot == new IntPtr(-1)) return result;
            try
            {
                var entry = new ProcessEntry
                {
                    Size = (uint)Marshal.SizeOf(typeof(ProcessEntry))
                };
                if (!Process32FirstW(snapshot, ref entry)) return result;
                do
                {
                    result[(int)entry.ProcessId] = (int)entry.ParentProcessId;
                }
                while (Process32NextW(snapshot, ref entry));
            }
            finally
            {
                CloseHandle(snapshot);
            }
            return result;
        }

        public void Dispose()
        {
            var handle = _handle;
            _handle = IntPtr.Zero;
            if (handle != IntPtr.Zero) CloseHandle(handle);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessEntry
        {
            public uint Size;
            public uint Usage;
            public uint ProcessId;
            public IntPtr DefaultHeapId;
            public uint ModuleId;
            public uint Threads;
            public uint ParentProcessId;
            public int BasePriority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string ExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(
            uint access,
            [MarshalAs(UnmanagedType.Bool)] bool inherit,
            uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessTimes(
            IntPtr process,
            out long created,
            out long exited,
            out long kernel,
            out long user);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(
            IntPtr process,
            uint flags,
            StringBuilder path,
            ref uint length);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TerminateProcess(
            IntPtr process,
            uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(
            IntPtr handle,
            uint milliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(
            uint flags,
            uint processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32FirstW(
            IntPtr snapshot,
            ref ProcessEntry entry);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32NextW(
            IntPtr snapshot,
            ref ProcessEntry entry);
    }
}
