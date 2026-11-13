using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace ClipTranslator.Infrastructure
{
    public interface IClipboardService
    {
        void Initialize(IntPtr hWnd);
        void Cleanup();

        bool ProcessWindowMessage(int msg);

        Task<bool> WaitClipboardChangedAsync(TimeSpan timeout);

        string? GetText();
        void SetText(string text);
    }

    public class ClipboardService : IClipboardService
    {
        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private readonly TagLogger _logger = new(nameof(ClipboardService));
        private IntPtr _hWnd = IntPtr.Zero;
        private TaskCompletionSource<bool>? _tcs;

        public void Initialize(IntPtr hWnd)
        {
            _hWnd = hWnd;
            AddClipboardFormatListener(_hWnd);
        }

        public void Cleanup()
        {
            if (_hWnd != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(_hWnd);
            }
        }

        public async Task<bool> WaitClipboardChangedAsync(TimeSpan timeout)
        {
            _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using var cts = new CancellationTokenSource(timeout);
            try
            {
                await _tcs.Task.WaitAsync(cts.Token);
                return true;
            }
            catch (OperationCanceledException)
            {
                // timed out
                return false;
            }
            finally
            {
                _tcs = null;
            }
        }

        public bool ProcessWindowMessage(int msg)
        {
            if (msg != WM_CLIPBOARDUPDATE)
            {
                return false;
            }
            _tcs?.TrySetResult(true);
            return true;
        }

        public string? GetText()
        {
            if (!Clipboard.ContainsText())
            {
                return null;
            }
            return Clipboard.GetText();
        }
        public void SetText(string text)
        {
            Clipboard.SetText(text);
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    }
}
