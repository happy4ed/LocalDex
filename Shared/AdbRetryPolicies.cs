using System;
using System.Collections.Generic;

namespace DexManager.Services
{
    /// <summary>
    /// Spaces out automatic wireless reconnects per endpoint. The caller
    /// synchronizes access.
    /// </summary>
    public sealed class ReconnectBackoff
    {
        private static readonly int[] DelaySeconds = { 5, 10, 30, 60, 300 };
        private readonly Dictionary<string, Entry> _entries =
            new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public bool IsDue(string endpoint, DateTime nowUtc)
        {
            Entry entry;
            return !_entries.TryGetValue(endpoint ?? string.Empty, out entry) ||
                nowUtc >= entry.NextAttemptUtc ||
                // The system clock was moved back.
                entry.NextAttemptUtc - nowUtc >
                    TimeSpan.FromSeconds(DelaySeconds[DelaySeconds.Length - 1]);
        }

        // Returns the delay before the next attempt.
        public TimeSpan RecordFailure(string endpoint, DateTime nowUtc)
        {
            var key = endpoint ?? string.Empty;
            Entry entry;
            if (!_entries.TryGetValue(key, out entry))
            {
                entry = new Entry();
                _entries.Add(key, entry);
            }
            var delay = TimeSpan.FromSeconds(
                DelaySeconds[Math.Min(entry.Failures, DelaySeconds.Length - 1)]);
            entry.Failures++;
            entry.NextAttemptUtc = nowUtc + delay;
            return delay;
        }

        public void Reset(string endpoint)
        {
            _entries.Remove(endpoint ?? string.Empty);
        }

        public void ResetAll()
        {
            _entries.Clear();
        }

        private sealed class Entry
        {
            internal int Failures;
            internal DateTime NextAttemptUtc;
        }
    }

    public enum AdbRecoveryDecision
    {
        None = 0,
        // Recovery is needed, but a running session would be cut off.
        Deferred = 1,
        Recover = 2
    }

    /// <summary>
    /// Decides when a silent ADB server is restarted. Used only by the device
    /// monitor's single polling thread.
    /// </summary>
    public sealed class AdbRecoveryPolicy
    {
        public const int FailureThreshold = 5;
        private static readonly int[] IntervalMinutes = { 1, 2, 5, 10 };
        private static readonly TimeSpan StableTime = TimeSpan.FromMinutes(10);
        private int _failures;
        private int _recoveries;
        private DateTime _lastRecoveryUtc = DateTime.MinValue;

        public void RecordSuccess(DateTime nowUtc)
        {
            _failures = 0;
            // A server that fails again soon keeps the longer interval.
            if (_recoveries > 0 && nowUtc - _lastRecoveryUtc >= StableTime)
                _recoveries = 0;
        }

        public AdbRecoveryDecision RecordFailure(
            DateTime nowUtc,
            bool hasActiveSession)
        {
            if (_failures < FailureThreshold) _failures++;
            if (_failures < FailureThreshold) return AdbRecoveryDecision.None;
            if (_recoveries > 0)
            {
                var elapsed = nowUtc - _lastRecoveryUtc;
                var interval = TimeSpan.FromMinutes(IntervalMinutes[
                    Math.Min(_recoveries, IntervalMinutes.Length) - 1]);
                if (elapsed >= TimeSpan.Zero && elapsed < interval)
                    return AdbRecoveryDecision.None;
            }
            return hasActiveSession
                ? AdbRecoveryDecision.Deferred
                : AdbRecoveryDecision.Recover;
        }

        public void RecordRecovery(DateTime nowUtc)
        {
            _failures = 0;
            _recoveries++;
            _lastRecoveryUtc = nowUtc;
        }
    }
}
