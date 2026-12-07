using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;

namespace ClipTranslator.Platform.Windows;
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
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WINDOWPLACEMENT
    {
        public uint Length;
        public uint Flags;
        public uint ShowCmd;
        public POINT MinPosition;
        public POINT MaxPosition;
        public RECT NormalPosition;
        // WebでWINDOWPLACEMENTを見ると、rcDeviceメンバーがあるように見えるが、
        // 実際には _MAC が定義されているときだけ有効になるメンバーらしい
        // https://learn.microsoft.com/ja-jp/windows/win32/api/winuser/ns-winuser-windowplacement
        // よって以下のメンバーをコメントアウトする
        // public RECT Device; 
    }

    private static readonly ImmutableArray<(uint ShowCmd, WindowPlacementState State)> SHOWCMD_STATE_ITEMS = [
        (SW_SHOWNORMAL, WindowPlacementState.Normal),
        (SW_SHOWMINIMIZED, WindowPlacementState.Minimized),
        (SW_SHOWMAXIMIZED, WindowPlacementState.Maximized),
        ];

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

    public static async Task SetForegroundAsync(IntPtr hWnd, CancellationToken ct)
    {
        _logger.Debug($"{nameof(SetForegroundAsync)} started.");
        try
        {
            SetForeground(hWnd);
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var hWndFG = WindowHelper.GetForeground();
                if (hWndFG == hWnd)
                {
                    return;
                }
                await Task.Delay(100, ct);
            }
        }
        finally
        {
            _logger.Debug($"{nameof(SetForegroundAsync)} ended.");
        }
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

    public static void SetWindowBounds(IntPtr hWnd, Rect bounds)
    {
        if (IsZoomed(hWnd) || IsIconic(hWnd))
        {
            ShowWindow(hWnd, SW_RESTORE);
        }
        var x = (int)Math.Floor(bounds.X);
        var y = (int)Math.Floor(bounds.Y);
        var w = (int)Math.Ceiling(bounds.Width);
        var h = (int)Math.Ceiling(bounds.Height);
        SetWindowPos(hWnd, IntPtr.Zero, x, y, w, h, 0);
    }
    public static WindowPlacement GetWindowPlacement(IntPtr hWnd)
    {
        var wpRaw = new WINDOWPLACEMENT
        {
            Length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>()
        };
        if (!GetWindowPlacement(hWnd, ref wpRaw))
        {
            throw new Win32Exception();
        }
        var wp = new WindowPlacement(
            State: SHOWCMD_STATE_ITEMS
                .Where(e => e.ShowCmd == wpRaw.ShowCmd)
                .Select(e => e.State)
                .FirstOrDefault(WindowPlacementState.Normal),
            MinPosition: new WindowPosition(wpRaw.MinPosition.X, wpRaw.MinPosition.Y),
            MaxPosition: new WindowPosition(wpRaw.MaxPosition.X, wpRaw.MaxPosition.Y),
            NormalPosition: new WindowRectangle(
                wpRaw.NormalPosition.Left,
                wpRaw.NormalPosition.Top,
                wpRaw.NormalPosition.Right,
                wpRaw.NormalPosition.Bottom));
        return wp;
    }

    public static void SetWindowPlacement(IntPtr hWnd, WindowPlacement wp)
    {
        var wpRaw = new WINDOWPLACEMENT
        {
            Length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>(),
            Flags = 0,
            ShowCmd = SHOWCMD_STATE_ITEMS.Where(e => e.State == wp.State).Select(e => e.ShowCmd).First(),
            MinPosition = new POINT { X = wp.MinPosition.X, Y = wp.MinPosition.Y },
            MaxPosition = new POINT { X = wp.MaxPosition.X, Y = wp.MaxPosition.Y },
            NormalPosition = new RECT {
                Left = wp.NormalPosition.Left,
                Top = wp.NormalPosition.Top,
                Right = wp.NormalPosition.Right,
                Bottom = wp.NormalPosition.Bottom
            }
        };
        var r = SetWindowPlacement(hWnd, wpRaw);
        if (!r)
        {
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            _logger.Error(error, $"Failed to set window placement. hWnd: 0x{(nuint)hWnd:X}, windowPlacement: {wp}");
        }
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
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPlacement(IntPtr hWnd, in WINDOWPLACEMENT lpwndpl);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
}
