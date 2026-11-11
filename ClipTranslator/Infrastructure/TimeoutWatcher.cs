using System;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;

namespace ClipTranslator.Infrastructure
{
    public class TimeoutWatcher
    {
        private readonly Stopwatch _stopwatch;
        private readonly string _name;
        private readonly TimeSpan _timeout;

        public TimeoutWatcher(string name, TimeSpan timeout)
        {
            _stopwatch = Stopwatch.StartNew();
            _name = name;
            _timeout = timeout;
        }

        public void ThrowIfTimedOut()
        {
            if (_stopwatch.Elapsed >= _timeout)
            {
                throw new TimeoutException($"{_name} was timed out.");
            }
        }
    }
}
