using System.Diagnostics;
using DexManager.Models;
using DexManager.Services;
using DexManager.Utils;
using Xunit;

namespace DexManager.Tests
{
    // The gate is shared by the whole process, so nothing may run beside it.
    [CollectionDefinition("ProcessLaunchGate", DisableParallelization = true)]
    public class ProcessLaunchGateCollection
    {
    }

    [Collection("ProcessLaunchGate")]
    public class ProcessLaunchGateTests : IDisposable
    {
        private static readonly string Cmd =
            Path.Combine(Environment.SystemDirectory, "cmd.exe");

        public void Dispose()
        {
            ProcessLaunchGate.Open();
        }

        [Fact]
        public void ClosedGate_RefusesEveryLaunchAndCanOpenAgain()
        {
            if (!OperatingSystem.IsWindows()) return;
            var runner = new ProcessRunner(new LogService());
            Assert.False(runner.IsShutdownRequested);

            ProcessLaunchGate.Close();
            Assert.True(runner.IsShutdownRequested);
            Assert.True(runner.Run(Cmd, "/c exit 0", null, 5000, false).Canceled);
            Assert.Throws<OperationCanceledException>(() =>
                ProcessLaunchGate.Start(new ProcessStartInfo(Cmd, "/c exit 0")));

            // The shutdown was cancelled.
            ProcessLaunchGate.Open();
            Assert.False(runner.IsShutdownRequested);
            Assert.True(runner.Run(Cmd, "/c exit 0", null, 5000, false).IsSuccess);
        }

        [Fact]
        public async Task ClosedGate_KeepsTheResultOfACommandThatWasRunning()
        {
            if (!OperatingSystem.IsWindows()) return;
            var runner = new ProcessRunner(new LogService());
            var ping = Path.Combine(Environment.SystemDirectory, "ping.exe");
            var running = Task.Run(() =>
                runner.Run(ping, "-n 3 127.0.0.1", null, 15000, false));
            Thread.Sleep(500);
            ProcessLaunchGate.Close();
            var result = await running.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(result.Canceled);
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void ClosedGate_IsNotCountedAsAdbFailure()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var tools = new ProcessLeakTests.FakeTools();
            var log = new LogService();
            var settings = AppSettings.CreateDefault();
            settings.EnsureDefaults();
            var adb = new AdbService(tools.FailingAdb, 5000, new ProcessRunner(log), log);
            var wireless = new WirelessAdbService(
                adb, new SettingsService(log, tools.Root), settings, log);
            ProcessLaunchGate.Close();
            using (var monitor = new DeviceMonitorService(
                adb, wireless, new PhysicalDeviceRegistry(), log, 500, 500,
                new ScrcpyLaunchCoordinator(), () => false))
            {
                monitor.Start();
                Thread.Sleep(4000);
            }
            var recovering = LocalizationService.Format(
                "Log.DeviceMonitor.AdbRecovering", AdbRecoveryPolicy.FailureThreshold);
            Assert.DoesNotContain(log.GetSessionEntries(), line => line.Contains(recovering));
        }

        [Fact]
        public void ConfirmedShutdown_EndsOnlyToolsOfTheApplicationFolder()
        {
            if (!OperatingSystem.IsWindows()) return;
            using var app = new ProcessLeakTests.FakeTools();
            using var external = new ProcessLeakTests.FakeTools(app.Root + "-external");
            var sleep = "/c " + ProcessLeakTests.FakeTools.Sleep;
            using var scrcpy = app.Start(app.Scrcpy, sleep);
            using var proxy = app.Start(app.Proxy, sleep);
            using var adb = app.Start(app.Adb, sleep);
            using var userAdb = external.Start(external.Adb, sleep);
            Thread.Sleep(300);

            ProcessLaunchGate.Close();
            var cleanup = new BundledProcessCleanupService(new LogService());
            var watch = Stopwatch.StartNew();
            Assert.Equal(3, cleanup.TerminateForWindowsShutdown(app.Root, 1000));
            Assert.InRange(watch.ElapsedMilliseconds, 0, 2000);
            Assert.True(scrcpy.WaitForExit(1000));
            Assert.True(proxy.WaitForExit(1000));
            Assert.True(adb.WaitForExit(1000));
            Assert.False(userAdb.HasExited);
        }

        [Fact]
        public void ServicesStartHelpersOnlyThroughTheGate()
        {
            var root = AppContext.BaseDirectory;
            while (root != null && !File.Exists(Path.Combine(root, "DexManager.sln")))
                root = Path.GetDirectoryName(root);
            Assert.NotNull(root);
            foreach (var project in new[] { "DexManager", "DexManager.Core" })
            {
                foreach (var folder in new[] { "Services", "Utils" })
                {
                    foreach (var file in Directory.GetFiles(
                        Path.Combine(root, project, folder), "*.cs", SearchOption.AllDirectories))
                    {
                        // Lists processes with ps on macOS only.
                        if (Path.GetFileName(file) == "BundledProcessCleanupService.cs") continue;
                        var text = File.ReadAllText(file);
                        Assert.False(text.Contains(" process.Start()") ||
                            text.Contains(" Process.Start("), file);
                    }
                }
            }
        }
    }
}
