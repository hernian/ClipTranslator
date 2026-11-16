using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using ClipTranslator.Model;

namespace ClipTranslator.Infrastructure
{
    public class HotKeyEventArgs : EventArgs
    {
        public int Id { get; init; }
        public HotKeyEventArgs(int id) : base()
        {
            this.Id = id;
        }
    }

    /// <summary>
    /// ホットキーサービスのインタフェース(ViewModel向け)
    /// </summary>
    public interface IHotkeyService
    {
        event EventHandler<HotKeyEventArgs>? HotKeyPressed;
        void RegisterHotkey(int id, Hotkey? hotkey);
        void UnregisterHotkey(int id);
    }

    /// <summary>
    /// ホットキーサービスのインタフェース(View向け)
    /// </summary>
    public interface IHotkeyViewService
    {
        event EventHandler<HotKeyEventArgs>? HotKeyPressed;
        void SetWindow(IntPtr hWnd);
        bool ProcessWindowMessage(int msg, IntPtr wParam);
        void RegisterHotkey(int id, Hotkey? hotkey);
        void UnregisterHotkey(int id);
    }

    public class HotkeyService : IHotkeyService, IHotkeyViewService
    {
        public event EventHandler<HotKeyEventArgs>? HotKeyPressed;

        private readonly TagLogger _logger = new(nameof(HotkeyService));
        private readonly HashSet<int> _hotKeyIds = new();
        private IntPtr _hWnd;

        public void RegisterHotkey(int id, Hotkey? hotKey)
        {
            if (_hWnd == IntPtr.Zero)
            {
                throw new InvalidOperationException($"Registering a hotkey requires a Window. id: {id}");
            }
            if (hotKey is null)
            {
                this.UnregisterHotkey(id);
                return;
            }
            HotKeyHelper.Register(_hWnd, id, hotKey);
            _hotKeyIds.Add(id); // 重複登録は無視される
        }

        public void UnregisterHotkey(int id)
        {
            if (_hWnd == IntPtr.Zero)
            {
                // ホットキーの登録解除のときは_windowがnullなら無視する。
                // クリーンアップ処理に余計な例外は発生させない。
                return;
            }
            HotKeyHelper.Unregister(_hWnd, id);
            _hotKeyIds.Remove(id);
        }

        public void SetWindow(IntPtr hWnd)
        {
            _hWnd = hWnd;
        }

        public bool ProcessWindowMessage(int msg, IntPtr wParam)
        {
            if (msg == HotKeyHelper.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (_hotKeyIds.Contains(id))
                {
                    this.HotKeyPressed?.Invoke(this, new HotKeyEventArgs(id));
                    return true;
                }
            }
            return false;
        }
    }
}
