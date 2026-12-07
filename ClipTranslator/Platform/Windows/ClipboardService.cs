using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using ClipTranslator.Infrastructure;

namespace ClipTranslator.Platform.Windows
{
    public interface IClipboardService
    {
        void Initialize(IntPtr hWnd);
        void Cleanup();

        bool ProcessWindowMessage(int msg);

        Task<bool> WaitClipboardChangedAsync(TimeSpan timeout);

        string? GetText();
        void SetText(string text);

        Task<string?> GetTextAsync(CancellationToken ct);
        Task SetTextAsync(string text, CancellationToken ct);
    }

    public class ClipboardService : IClipboardService
    {
        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private readonly TagLogger _logger = new(nameof(ClipboardService));
        private readonly Dispatcher _dispatcher = Application.Current.Dispatcher;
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
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }

        public void SetText(string text)
        {
            Clipboard.SetText(text);
        }

        private const int RETRY_COUNT = 10;
        private const int RETRY_INTERVAL = 100;

        public async Task<string?> GetTextAsync(CancellationToken ct)
        {
            for (int i = 0; i < RETRY_INTERVAL; i++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var text = await _dispatcher.InvokeAsync(GetText);
                    return text;
                }
                catch (ExternalException) { }
                await Task.Delay(RETRY_INTERVAL, ct);
            }
            throw new InvalidOperationException("Failed to read text from clipboard.");
        }

        public async Task SetTextAsync(string text, CancellationToken ct)
        {
            for (int i = 0; i < RETRY_INTERVAL; i++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await _dispatcher.InvokeAsync(() => Clipboard.SetText(text));
                    return;
                }
                catch (ExternalException) { }
                await Task.Delay(RETRY_INTERVAL, ct);
            }
            throw new InvalidOperationException("Failed to write text to clipboard.");
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    }
}
