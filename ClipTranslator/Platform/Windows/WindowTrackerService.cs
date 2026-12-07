using System.Collections.Immutable;
using System.Windows;
using System.Windows.Threading;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;
using System.Text.Json;
using ClipTranslator.Platform.Repository;

namespace ClipTranslator.Platform.Windows
{
    public record WindowTrackerInfo(string Tag, IntPtr HWndTarget, WindowPlacement? WindowPlacement);

    public interface IWindowTrackerService : IDisposable
    {
        Task SetWindowAsync(string tag, IntPtr hWndTarget, CancellationToken ct);
        Task<WindowTrackerInfo> GetInfoAsync(CancellationToken ct);
    }

    public class WindowTrackerService : IWindowTrackerService
    {
        private static readonly ImmutableArray<WinEventRange> EVENT_RANGES = [
            new WinEventRange(WinEvents.SYSTEM_MINIMIZESTART, WinEvents.SYSTEM_MINIMIZEEND),
            new WinEventRange(WinEvents.OBJECT_LOCATIONCHANGE, WinEvents.OBJECT_LOCATIONCHANGE),
            new WinEventRange(WinEvents.OBJECT_DESTROY, WinEvents.OBJECT_DESTROY)
            ];

        public bool IsWindowClosed { get; private set; }

        private readonly TagLogger _logger = new(nameof(WindowTrackerService));
        private readonly IWindowPlacementRepository _windowPlacementRepository;
        private readonly Dispatcher _dispatcher = Application.Current.Dispatcher;
        private readonly DispatcherTimer _debounce;
        private string _tag = string.Empty;
        private IntPtr _hWndTarget;
        private IEnumerable<IntPtr>? _hooks = null;
        private WindowPlacement? _windowPlacement;
        private bool disposedValue;

        public WindowTrackerService(IWindowPlacementRepository windowPlacementRepository)
        {
            _logger.Debug("ctor started.");
            _windowPlacementRepository = windowPlacementRepository;
            _windowPlacement = windowPlacementRepository.Load();
            _debounce = new DispatcherTimer();
            _debounce.Tick += Debounce_Tick;
            _debounce.Interval = TimeSpan.FromMilliseconds(500);
            _logger.Debug("ctor ended.");
        }

        private void SetWindow(string tag, IntPtr hWndTarget)
        {
            _logger.Debug($"{nameof(SetWindow)} started. tag: {tag} hWndTarget: {hWndTarget:x8}");

            ThrowIfNotUiThread(nameof(SetWindow));

            _hWndTarget = IntPtr.Zero;
            WinEventHookHelper.Unhook(_hooks);
            _hooks = null;
            _windowPlacement = default;
            _tag = tag;
            _hWndTarget = hWndTarget;
            if (_hWndTarget != IntPtr.Zero)
            {
                _hooks = WinEventHookHelper.SetHooks(EVENT_RANGES, hWndTarget, (evt) => WinEventHook_Event(hWndTarget, evt));
                Capture();
            }
            _logger.Debug($"{nameof(SetWindow)} ended.");
        }

        public async Task SetWindowAsync(string tag, IntPtr hWndTarget, CancellationToken ct)
        {
            await _dispatcher.InvokeAsync(() =>
            {
                ct.ThrowIfCancellationRequested();
                SetWindow(tag, hWndTarget);
            });
        }

        public async Task<WindowTrackerInfo> GetInfoAsync(CancellationToken ct)
        {
            _logger.Debug($"{nameof(GetInfoAsync)} started.");
            var info = await _dispatcher.InvokeAsync(() =>
            {
                ct.ThrowIfCancellationRequested();
                return new WindowTrackerInfo(_tag, _hWndTarget, _windowPlacement);
            });
            _logger.Debug($"{nameof(GetInfoAsync)} ended. tag: {info.Tag}");
            return info;
        }

        /// <summary>
        /// 引数のhWndTargetはWinEventHookHelper.SetHooksを呼ぶときのhWndTargetを設定するように
        /// イベントハンドラをクロージャとして設定している。
        /// SetWindowが呼ばれて _hWndTargetが変化したあとに、旧い_hWndTaget(=hWndTarget)向けにイベントが発生しても
        /// 判定して無視できるようにした。
        /// </summary>
        /// <param name="hWndTarget"></param>
        /// <param name="evt"></param>
        private void WinEventHook_Event(IntPtr hWndTarget, WinEvents evt)
        {
            _logger.Debug($"{nameof(WinEventHook_Event)} started. evt: 0x{(uint)evt:x4}");
            if (hWndTarget == _hWndTarget)
            {
                if (evt == WinEvents.OBJECT_DESTROY)
                {
                    _logger.Debug("Tracked window was destroyed.");
                    // _hWndTarget を IntPtr.Zeroにすることで以降のイベント通知は無視される
                    // イベントハンドラ内でUnhookを呼ぶことは問題がない
                    _hWndTarget = IntPtr.Zero;
                    var hooks = _hooks;
                    _hooks = null;
                    WinEventHookHelper.Unhook(hooks);
                }
                else
                {
                    _debounce.Stop();
                    _debounce.Start();
                }
            }
            _logger.Debug($"{nameof(WinEventHook_Event)} ended.");
        }

        private void Debounce_Tick(object? sender, EventArgs e)
        {
            _logger.Debug($"{nameof(Debounce_Tick)} started.");
            _debounce.Stop();
            if (_hWndTarget != IntPtr.Zero)
            {
                Capture();
            }
            _logger.Debug($"{nameof(Debounce_Tick)} ended.");
        }

        private void Capture()
        {
            _logger.Debug($"{nameof(Capture)} started. _hWndTarget: {_hWndTarget:x8}");

            ThrowIfNotUiThread(nameof(SetWindow));

            if (_hWndTarget != IntPtr.Zero)
            {
                _windowPlacement = WindowHelper.GetWindowPlacement(_hWndTarget);
                _windowPlacementRepository.Save(_windowPlacement);
                _logger.Debug($"WindowPlacement: {_windowPlacement}");
            }
            _logger.Debug($"{nameof(Capture)} ended.");
        }

        private void ThrowIfNotUiThread(string methodName)
        {
            if (!_dispatcher.CheckAccess())
            {
                throw new InvalidOperationException($"{methodName} must be called on the UI thread.");
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            _logger.Debug($"{nameof(Dispose)} started. disposing: {disposing}");
            if (!disposedValue)
            {
                if (disposing)
                {
                    // TODO: マネージド状態を破棄します (マネージド オブジェクト)
                    _hWndTarget = IntPtr.Zero;
                    WinEventHookHelper.Unhook(_hooks);
                    _hooks = null;
                }

                // TODO: アンマネージド リソース (アンマネージド オブジェクト) を解放し、ファイナライザーをオーバーライドします
                // TODO: 大きなフィールドを null に設定します
                disposedValue = true;
            }
            _logger.Debug($"{nameof(Dispose)} ended.");
        }

        // // TODO: 'Dispose(bool disposing)' にアンマネージド リソースを解放するコードが含まれる場合にのみ、ファイナライザーをオーバーライドします
        // ~WindowTrackerService()
        // {
        //     // このコードを変更しないでください。クリーンアップ コードを 'Dispose(bool disposing)' メソッドに記述します
        //     Dispose(disposing: false);
        // }

        public void Dispose()
        {
            // このコードを変更しないでください。クリーンアップ コードを 'Dispose(bool disposing)' メソッドに記述します
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
