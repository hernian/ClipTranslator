using System.Windows;
using System.Windows.Automation;
using ClipTranslator.Platform.Windows;

namespace ClipTranslator.Infrastructure
{
    public class WindowWatcher : IDisposable
    {
        public static async Task<WindowWatcher> CreateAsync(IntPtr hWnd, CancellationToken ct)
        {
            var windowElement = await AutomationElementHelper.GetWindowElementAsync(hWnd, ct);
            var res = new WindowWatcher(hWnd, windowElement);
            return res;
        }

        public event EventHandler? WindowClosed;
        public event EventHandler? WindowBoundsChanged;

        public IntPtr HWnd => _hWnd;
        public AutomationElement Window => _windowElement;
        public bool IsWindowClosed => _isWindowClosed;

        public Rect Bounds
        {
            get
            {
                lock (_lock)
                {
                    return _bounds;
                }
            }
        }

        public bool IsValidWindow
        {
            get
            {
                if (_isWindowClosed)
                {
                    return false;
                }
                if (!WindowHelper.IsWindow(_hWnd))
                {
                    return false;
                }
                try
                {
                    // _windowElementが有効かどうかを確認するために ControlPropertyの値を取得する。
                    // 正常に取得できれば_windowElementは有効であると見做す。
                    // 取得した値には興味がない。
                    _ = _windowElement.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, nameof(IsValidWindow));
                    return false;
                }
                return true;
            }
        }

        private readonly TagLogger _logger = new(nameof(WindowWatcher));
        private readonly IntPtr _hWnd;
        private readonly AutomationElement _windowElement;
        private readonly int[] _runtimeId;
        private readonly object _lock = new object();
        private bool _isWindowClosed = false;

        private int _disposed;

        private Rect _bounds;　// プロパティ Bounds 経由でアクセスすること

        public WindowWatcher(IntPtr hWnd, AutomationElement windowElement)
        {
            _hWnd = hWnd;
            _windowElement = windowElement;
            _runtimeId = _windowElement.GetRuntimeId();
            Automation.AddAutomationEventHandler(
                WindowPattern.WindowClosedEvent,
                _windowElement,
                TreeScope.Element,
                OnWindowClosed);
            Automation.AddAutomationPropertyChangedEventHandler(
                _windowElement,
                TreeScope.Element,
                OnBoundsChanged,
                AutomationElement.BoundingRectangleProperty);
        }

        private void OnWindowClosed(object sender, AutomationEventArgs e)
        {
            if (_disposed != 0)
            {
                return;
            }
            if (e is WindowClosedEventArgs a)
            {
                if (a.GetRuntimeId().AsSpan().SequenceEqual(_runtimeId))
                {
                    _isWindowClosed = true;
                    this.WindowClosed?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private void OnBoundsChanged(object sender, AutomationPropertyChangedEventArgs e)
        {
            if (_disposed != 0)
            {
                return;
            }
            var isChanged = false;
            lock (_lock)
            {
                var oldValue = _bounds;
                _bounds = (Rect)e.NewValue;
                isChanged = oldValue != _bounds;
            }
            if (isChanged)
            {
                this.WindowBoundsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Dispose()
        {
            _logger.Debug(nameof(Dispose));
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            try
            {
                Automation.RemoveAutomationPropertyChangedEventHandler(_windowElement, OnBoundsChanged);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, nameof(WindowWatcher));
            }
            try
            {
                Automation.RemoveAutomationEventHandler(WindowPattern.WindowClosedEvent, _windowElement, OnWindowClosed);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, nameof(WindowWatcher));
            }
        }
    }
}
