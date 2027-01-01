using System.Diagnostics;
using DexManager.Models;
using DexManager.Services;
using DexManager.Utils;
using Xunit;

namespace DexManager.Tests
{
    public class ProcessLeakTests
    {
        private static readonly DateTime Start =
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void ReconnectBackoff_GrowsPerEndpointAndResets()
        {
            var backoff = new ReconnectBackoff();
            Assert.True(backoff.IsDue("a:5555", Start));
            var delays = Enumerable.Range(0, 7)
                .Select(_ => (int)backoff.RecordFailure("a:5555", Start).TotalSeconds)
                .ToArray();
            Assert.Equal(new[] { 5, 10, 30, 60, 300, 300, 300 }, delays);
            Assert.False(backoff.IsDue("A:5555", Start.AddSeconds(299)));
            Assert.True(backoff.IsDue("a:5555", Start.AddSeconds(300)));
            Assert.True(backoff.IsDue("b:5555", Start));
            Assert.True(backoff.IsDue("a:5555", Start.AddDays(-1)));

            backoff.Reset("a:5555");
            Assert.True(backoff.IsDue("a:5555", Start));
            Assert.Equal(5, backoff.RecordFailure("a:5555", Start).TotalSeconds);
            backoff.ResetAll();
            Assert.True(backoff.IsDue("a:5555", Start));
        }

        [Fact]
        public void AdbRecovery_NeedsFiveFailuresInARow()
        {
            var policy = new AdbRecoveryPolicy();
            for (var i = 0; i < 4; i++)
                Assert.Equal(AdbRecoveryDecision.None, policy.RecordFailure(Start, false));
            policy.RecordSuccess(Start);
            for (var i = 0; i < 4; i++)
                Assert.Equal(AdbRecoveryDecision.None, policy.RecordFailure(Start, false));
            Assert.Equal(AdbRecoveryDecision.Deferred, policy.RecordFailure(Start, true));
            Assert.Equal(AdbRecoveryDecision.Recover, policy.RecordFailure(Start, false));
        }

        [Fact]
        public void AdbRecovery_RepeatsAfterOneTwoFiveTenMinutes()
        {
            var policy = new AdbRecoveryPolicy();
            var now = Start;
            Fail(policy, now, 4);
            Assert.Equal(AdbRecoveryDecision.Recover, policy.RecordFailure(now, false));
            foreach (var minutes in new[] { 1, 2, 5, 10, 10 })
            {
                policy.RecordRecovery(now);
                // A short success must not shorten the interval.
                policy.RecordSuccess(now);
                Fail(policy, now, 5);
                Assert.Equal(AdbRecoveryDecision.None,
                    policy.RecordFailure(now.AddMinutes(minutes).AddSeconds(-1), false));
                now = now.AddMinutes(minutes);
                Assert.Equal(AdbRecoveryDecision.Recover, policy.RecordFailure(now, false));
            }
            policy.RecordRecovery(now);
            policy.RecordSuccess(now.AddMinutes(10));
            Fail(policy, now.AddMinutes(10), 4);
            Assert.Equal(AdbRecoveryDecision.Recover,
                policy.RecordFailure(now.AddMinutes(10), false));
        }

        [Fact]
        public void StopPolicy_WaitsLongerThanScrcpyServerShutdown()
        {
            Assert.True(ScrcpyStopPolicy.GracefulStopWaitMs >= 2000);
            Assert.True(ScrcpyStopPolicy.ShouldWaitForNaturalExit(true, false));
            Assert.True(ScrcpyStopPolicy.ShouldWaitForNaturalExit(false, true));
            Assert.False(ScrcpyStopPolicy.ShouldWaitForNaturalExit(false, false));
        }

        [Fact]
        public async Task LaunchCoordinator_TryRunExclusiveDoesNotWait()
        {
            var coordinator = new ScrcpyLaunchCoordinator();
            var ran = false;
            Assert.True(coordinator.TryRunExclusive(() => ran = true));
            Assert.True(ran);
            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var holder = Task.Run(() => coordinator.RunExclusive(() =>
            {
                entered.Set();
                release.Wait();
            }));
            Assert.True(entered.Wait(5000));
            Assert.False(coordinator.TryRunExclusive(() => ran = false));
            release.Set();
            await holder.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(ran);
        }

        [Fact]
        public void RuntimeSessions_ReportActiveUse()
        {
            var sessions = new DeviceRuntimeSessionRegistry();
            Assert.False(sessions.HasActiveSession);
            sessions.SetSingleWindow("PHONE", 1, 5, 6, IntPtr.Zero, false, false);
            Assert.True(sessions.HasActiveSession);
            sessions.ClearSingleWindow("PHONE", 1);
            Assert.False(sessions.HasActiveSession);
            sessions.SetPhoneToPcActiveTransfers("PHONE", 1);
            Assert.True(sessions.HasActiveSession);
        }

        [Fact]
        public void ChildCleanup_EndsOrphansButKeepsDaemonAndUnrelatedAdb()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new FakeTools();
            tools.Script("proxy-run.cmd", "\"" + tools.Adb + "\" /c .\\shell-run.cmd");
            tools.Script("shell-run.cmd", FakeTools.Sleep);
            // This adb starts another adb below itself, like the daemon.
            tools.Script("starter-run.cmd", "\"" + tools.Adb + "\" /c .\\daemon-run.cmd");
            tools.Script("daemon-run.cmd", FakeTools.Sleep);
            tools.Script("scrcpy-run.cmd",
                "start \"\" /b \"" + tools.Proxy + "\" /c .\\proxy-run.cmd\r\n" +
                "start \"\" /b \"" + tools.Adb + "\" /c .\\starter-run.cmd\r\n" +
                FakeTools.Sleep);

            using var unrelated = tools.Start(tools.Adb, "/c .\\shell-run.cmd");
            using var scrcpy = tools.Start(tools.Scrcpy, "/c .\\scrcpy-run.cmd");
            using var children = new ScrcpyChildProcesses(
                scrcpy, new[] { tools.Adb }, tools.Proxy);

            // proxy + its adb + starter adb + daemon adb + unrelated adb
            Assert.True(tools.WaitForCount(1, 4), tools.Describe());
            var daemon = tools.FindChildOfAdb();
            Assert.NotNull(daemon);

            scrcpy.Kill();
            Assert.True(scrcpy.WaitForExit(3000));
            // Orphans outlive scrcpy: this is the reported leak.
            Assert.True(tools.WaitForCount(1, 4), tools.Describe());

            Assert.Equal(3, children.TerminateRemaining(200));
            Assert.True(tools.WaitForCount(0, 2), tools.Describe());
            Assert.False(daemon.HasExited);
            Assert.False(unrelated.HasExited);
            daemon.Dispose();
        }

        [Fact]
        public void ChildCleanup_LeavesNothingToDoWhenHelpersExitThemselves()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new FakeTools();
            using var scrcpy = tools.Start(tools.Scrcpy, "/c exit 0");
            using var children = new ScrcpyChildProcesses(
                scrcpy, new[] { tools.Adb }, tools.Proxy);
            Assert.True(scrcpy.WaitForExit(3000));
            Assert.Equal(0, children.TerminateRemaining(200));
        }

        [Fact]
        public void OutputWait_IsLimitedWhileAnotherProcessHoldsThePipe()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new FakeTools();
            // The helper is not a followed tool, so it stays alive.
            tools.Script("scrcpy-run.cmd",
                "start \"\" /b \"" + tools.Other + "\" /c " + FakeTools.Sleep);
            using var scrcpy = tools.Start(tools.Scrcpy, "/c .\\scrcpy-run.cmd", true);
            using var children = new ScrcpyChildProcesses(
                scrcpy, new[] { tools.Adb }, tools.Proxy);
            scrcpy.BeginOutputReadLine();
            scrcpy.BeginErrorReadLine();
            Assert.True(scrcpy.WaitForExit(3000));
            var watch = Stopwatch.StartNew();
            Assert.False(children.WaitForOutputEnd(300));
            Assert.InRange(watch.ElapsedMilliseconds, 200, 3000);
        }

        [Fact]
        public void StartupSweep_EndsOnlyToolsInsideTheApplicationFolder()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var app = new FakeTools();
            // Same prefix as the application folder, but another folder.
            using var external = new FakeTools(app.Root + "-external");
            using var oldScrcpy = app.Start(app.Scrcpy, "/c " + FakeTools.Sleep);
            using var oldAdb = app.Start(app.Adb, "/c " + FakeTools.Sleep);
            using var oldProxy = app.Start(app.Proxy, "/c " + FakeTools.Sleep);
            using var userScrcpy = external.Start(external.Scrcpy, "/c " + FakeTools.Sleep);
            using var userAdb = external.Start(external.Adb, "/c " + FakeTools.Sleep);
            Thread.Sleep(300);

            var cleanup = new BundledProcessCleanupService(new LogService());
            Assert.Equal(3, cleanup.TerminateLeftoversFromEarlierRun(app.Root));
            Assert.True(oldScrcpy.WaitForExit(3000));
            Assert.True(oldAdb.WaitForExit(3000));
            Assert.True(oldProxy.WaitForExit(3000));
            Assert.False(userScrcpy.HasExited);
            Assert.False(userAdb.HasExited);
        }

        [Fact]
        public void WirelessReconnect_WaitsAfterFailureUntilSettingsChange()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new FakeTools();
            var log = new LogService();
            var settings = AppSettings.CreateDefault();
            settings.EnsureDefaults();
            var profile = settings.GetOrCreateDeviceWirelessConnection("serial:TEST", false);
            profile.Mode = AdbConnectionMode.Wireless;
            profile.WirelessHost = "127.0.0.1";
            profile.WirelessPort = 5555;
            profile.AutoReconnect = true;
            var service = new WirelessAdbService(
                new AdbService(tools.FailingAdb, 5000, new ProcessRunner(log), log),
                new SettingsService(log, tools.Root),
                settings,
                log);
            var marker = LocalizationService.Format(
                "Log.Wireless.ReconnectDelayed", "127.0.0.1:5555", 5);
            int Attempts() => log.GetSessionEntries().Count(line => line.Contains(marker));

            Assert.False(service.TryReconnect(false));
            Assert.Equal(1, Attempts());
            Assert.False(service.TryReconnect(false));
            Assert.Equal(1, Attempts());
            service.SynchronizeTargetWithSettings();
            Assert.False(service.TryReconnect(false));
            Assert.Equal(2, Attempts());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void DeviceMonitor_RestartsSilentAdbOnlyWithoutActiveSession(bool active)
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new FakeTools();
            var log = new LogService();
            var settings = AppSettings.CreateDefault();
            settings.EnsureDefaults();
            var adb = new AdbService(tools.FailingAdb, 5000, new ProcessRunner(log), log);
            var wireless = new WirelessAdbService(
                adb, new SettingsService(log, tools.Root), settings, log);
            var recovering = LocalizationService.Format(
                "Log.DeviceMonitor.AdbRecovering", AdbRecoveryPolicy.FailureThreshold);
            var deferred = LocalizationService.Get("Log.DeviceMonitor.AdbRecoveryDeferred");
            int Count(string text) => log.GetSessionEntries().Count(line => line.Contains(text));

            using (var monitor = new DeviceMonitorService(
                adb, wireless, new PhysicalDeviceRegistry(), log, 500, 500,
                new ScrcpyLaunchCoordinator(), () => active))
            {
                monitor.Start();
                var watch = Stopwatch.StartNew();
                while (Count(active ? deferred : recovering) == 0 &&
                    watch.ElapsedMilliseconds < 20000) Thread.Sleep(50);
                Thread.Sleep(1500);
            }
            Assert.Equal(active ? 0 : 1, Count(recovering));
            Assert.Equal(active ? 1 : 0, Count(deferred));
            Assert.Equal(active ? 0 : 1, log.GetSessionEntries()
                .Count(line => line.Contains("kill-server")));
        }

        private static void Fail(AdbRecoveryPolicy policy, DateTime now, int count)
        {
            for (var i = 0; i < count; i++) policy.RecordFailure(now, false);
        }

        // Copies of cmd.exe under the names of the real tools.
        internal sealed class FakeTools : IDisposable
        {
            internal static readonly string Sleep =
                "\"" + Path.Combine(Environment.SystemDirectory, "ping.exe") +
                "\" -n 30 127.0.0.1 >nul";

            internal FakeTools(string root = null)
            {
                Root = root ?? Path.Combine(
                    Path.GetTempPath(),
                    "localdex-leak-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Root);
                Scrcpy = Copy("cmd.exe", "scrcpy.exe");
                Adb = Copy("cmd.exe", "adb.exe");
                Proxy = Copy("cmd.exe", "LocalDexAdbProxy.exe");
                Other = Copy("cmd.exe", "other.exe");
                FailingAdb = Copy("find.exe", "failing-adb.exe");
            }

            internal string Root { get; }
            internal string Scrcpy { get; }
            internal string Adb { get; }
            internal string Proxy { get; }
            internal string Other { get; }
            internal string FailingAdb { get; }

            internal void Script(string name, string body)
            {
                File.WriteAllText(Path.Combine(Root, name), "@echo off\r\n" + body + "\r\n");
            }

            internal Process Start(string path, string arguments, bool redirect = false)
            {
                return Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = arguments,
                    WorkingDirectory = Root,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = redirect,
                    RedirectStandardError = redirect
                });
            }

            internal bool WaitForCount(int proxies, int adbs)
            {
                var watch = Stopwatch.StartNew();
                while (watch.ElapsedMilliseconds < 8000)
                {
                    if (Count(Proxy) == proxies && Count(Adb) == adbs) return true;
                    Thread.Sleep(50);
                }
                return false;
            }

            internal string Describe()
            {
                return "proxy=" + Count(Proxy) + ", adb=" + Count(Adb);
            }

            internal Process FindChildOfAdb()
            {
                var parents = ProcessIdentity.GetParentMap();
                var adbs = Running(Adb);
                var ids = adbs.Select(process => process.Id).ToHashSet();
                Process found = null;
                foreach (var process in adbs)
                {
                    if (found == null && parents.TryGetValue(process.Id, out var parent) &&
                        ids.Contains(parent)) found = process;
                    else process.Dispose();
                }
                return found;
            }

            public void Dispose()
            {
                // Each stand-in ends with its ping; end both.
                foreach (var path in new[] { Scrcpy, Proxy, Adb, Other })
                {
                    foreach (var process in Running(path))
                    {
                        using (process)
                        {
                            try { process.Kill(true); process.WaitForExit(2000); }
                            catch { }
                        }
                    }
                }
                for (var i = 0; i < 10; i++)
                {
                    try { Directory.Delete(Root, true); return; }
                    catch { Thread.Sleep(100); }
                }
            }

            private string Copy(string source, string name)
            {
                var target = Path.Combine(Root, name);
                if (OperatingSystem.IsWindows())
                    File.Copy(Path.Combine(Environment.SystemDirectory, source), target);
                return target;
            }

            private int Count(string path)
            {
                var running = Running(path);
                foreach (var process in running) process.Dispose();
                return running.Count;
            }

            private static List<Process> Running(string path)
            {
                var result = new List<Process>();
                foreach (var process in Process.GetProcessesByName(
                    Path.GetFileNameWithoutExtension(path)))
                {
                    string actual = null;
                    try { actual = process.MainModule?.FileName; }
                    catch { }
                    if (string.Equals(actual, path, StringComparison.OrdinalIgnoreCase))
                        result.Add(process);
                    else
                        process.Dispose();
                }
                return result;
            }
        }
    }
}
