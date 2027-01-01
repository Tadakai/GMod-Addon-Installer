using System;
using System.Diagnostics;

namespace GmodAddonInstaller.UI
{
    /// <summary>Forwards trace lines, with the time, to the debug log.</summary>
    internal sealed class LogListener : TraceListener
    {
        private readonly Action<string> append;

        public LogListener(Action<string> append) => this.append = append;

        public override void Write(string message) => WriteLine(message);

        public override void WriteLine(string message) => append(DateTime.Now.ToString("HH:mm:ss.fff ") + message);
    }
}
