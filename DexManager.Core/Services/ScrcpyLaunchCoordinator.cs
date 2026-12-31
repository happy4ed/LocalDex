using System;
using System.Threading;

namespace DexManager.Services
{
    public sealed class ScrcpyLaunchCoordinator
    {
        private readonly object _syncRoot = new object();

        public void RunExclusive(Action action)
        {
            if (action == null) throw new ArgumentNullException("action");
            lock (_syncRoot)
            {
                action();
            }
        }

        // Returns false at once when another launch or stop is in progress.
        public bool TryRunExclusive(Action action)
        {
            if (action == null) throw new ArgumentNullException("action");
            if (!Monitor.TryEnter(_syncRoot)) return false;
            try
            {
                action();
                return true;
            }
            finally
            {
                Monitor.Exit(_syncRoot);
            }
        }

        public T RunExclusive<T>(Func<T> action)
        {
            if (action == null) throw new ArgumentNullException("action");
            lock (_syncRoot)
            {
                return action();
            }
        }
    }
}
