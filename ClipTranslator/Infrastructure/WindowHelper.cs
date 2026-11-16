using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using Serilog.Core;

namespace ClipTranslator.Infrastructure
{
    public enum ZOrderOption
    {
        Unchanged,
        Top,
        Bottom,
        TopMost,
        NoTopMost
    }
    public enum WindowVisibility
    {
        Unchanged,
        Show,
        Hide
    }

    public record SetWindowPosParam(
        bool ChangeSize = false,
        bool ChangePosition = false,
        ZOrderOption ZOrder = ZOrderOption.Unchanged,
        bool Activate = false,
        WindowVisibility Visibility = WindowVisibility.Unchanged,
        int X = 0,
        int Y = 0,
        int Width = 0,
        int Height = 0);

    [Flags]
    public enum WindowStyle : uint
    {
        ICONIC = 0x20000000,
        MAXIMIZE = 0x01000000,
        VISIBLE = 0x10000000
    }

    public static class WindowHelper
    {
        private static readonly TagLogger _logger = new(nameof(WindowHelper));

        public static IntPtr FindWindowByTitleContains(string keyword)
        {
            _logger.Debug($"{nameof(FindWindowByTitleContains)}. keyword: {keyword}");
            IntPtr found = IntPtr.Zero;
            var sb = new System.Text.StringBuilder(256);

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindow(hWnd))
                {
                    return true;
                }
                if (!IsWindowVisible(hWnd))
                {
                    return true;
                }
                GetWindowText(hWnd, sb, sb.Capacity);
                var title = sb.ToString();
                _logger.Debug($"WindowTitle: {title}");
                if (title.Contains(keyword))
                {
                    found = hWnd;
                    return false; // 列挙停止
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }
        public static void SetForeground(IntPtr hWnd)
        {
            if (!IsWindow(hWnd))
            {
                throw new InvalidOperationException($"SetForeground failed. hWnd: 0x{(nuint)hWnd:X16}");
            }
            SetForegroundWindow(hWnd);
        }

        public static IntPtr GetForeground()
        {
            return GetForegroundWindow();
        }

        public static bool IsVisible(IntPtr hWnd)
        {
            if (!IsWindow(hWnd))
            {
                throw new InvalidOperationException($"IsVisible failed. hWnd: 0x{(nuint)hWnd:X16}");
            }
            return IsWindowVisible(hWnd);
        }

        public static WindowStyle GetWindowStyle(IntPtr hWnd)
        {
            var r = GetWindowLongPtr(hWnd, GWL_STYLE);
            return (WindowStyle)r.ToInt32();
        }

        public static void SetWindowBounds(IntPtr hWnd, Rectangle bounds)
        {
            SetWindowPos(hWnd, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0);
        }

        public static void SetWindowPos(IntPtr hWnd, SetWindowPosParam p)
        {
            // hWndInsertAfter の決定
            IntPtr insertAfter = p.ZOrder switch
            {
                ZOrderOption.Top => HWND_TOP,
                ZOrderOption.Bottom => HWND_BOTTOM,
                ZOrderOption.TopMost => HWND_TOPMOST,
                ZOrderOption.NoTopMost => HWND_NOTOPMOST,
                _ => IntPtr.Zero // Unchanged
            };

            // フラグ生成
            uint flags = 0;

            if (!p.ChangeSize)
                flags |= SWP_NOSIZE;

            if (!p.ChangePosition)
                flags |= SWP_NOMOVE;

            if (p.ZOrder == ZOrderOption.Unchanged)
                flags |= SWP_NOZORDER;

            if (!p.Activate)
                flags |= SWP_NOACTIVATE;

            flags |= p.Visibility switch
            {
                WindowVisibility.Show => SWP_SHOWWINDOW,
                WindowVisibility.Hide => SWP_HIDEWINDOW,
                _ => 0
            };

            SetWindowPos(hWnd, insertAfter, p.X, p.Y, p.Width, p.Height, flags);
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        public const int GWL_STYLE = -16;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNORMAL = 1;
        public const int SW_SHOWMINIMIZED = 2;
        public const int SW_SHOWMAXIMIZED = 3;
        public const int SW_SHOWNOACTIVATE = 4;
        public const int SW_SHOW = 5;
        public const int SW_MINIMIZE = 6;
        public const int SW_SHOWMINNOACTIVE = 7;
        public const int SW_SHOWNA = 8;
        public const int SW_RESTORE = 9;
        public const int SW_SHOWDEFAULT = 10;
        public const int SW_FORCEMINIMIZE = 11;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOREDRAW = 0x0008;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_HIDEWINDOW = 0x0080;
        public const uint SWP_NOCOPYBITS = 0x0100;
        public const uint SWP_NOOWNERZORDER = 0x0200;
        public const uint SWP_NOSENDCHANGING = 0x0400;
        public const uint SWP_DRAWFRAME = SWP_FRAMECHANGED;
        public const uint SWP_NOREPOSITION = SWP_NOOWNERZORDER;
        public const uint SWP_DEFERERASE = 0x2000;
        public const uint SWP_ASYNCWINDOWPOS = 0x4000;

        public static readonly IntPtr HWND_TOP = new IntPtr(0);
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    }
}
