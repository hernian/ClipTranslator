using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using System.Runtime.InteropServices;
using ClipTranslator.Infrastructure;

namespace ClipTranslator.Platform.Windows
{
    public delegate void WinEventCallback(WinEvents evt);

    public enum WinEvents {
        SYSTEM_MINIMIZESTART = 0x0016,
        SYSTEM_MINIMIZEEND = 0x0017,
        OBJECT_DESTROY = 0x8001,
        OBJECT_LOCATIONCHANGE = 0x800b
    }

    public record WinEventRange(WinEvents Min, WinEvents Max);

    public static class WinEventHookHelper
    {
        private static readonly TagLogger _logger = new(nameof(WinEventHookHelper));
        
        public static IEnumerable<IntPtr> SetHooks(IEnumerable<WinEventRange> eventRanges, IntPtr hWndTarget, WinEventCallback callback)
        {
            _logger.Error($"{nameof(SetHooks)} started.");
            void Proc(IntPtr hook, uint evt, IntPtr hWnd, int idObject, int idChild, uint tid, uint time)
            {
                if (hWnd != hWndTarget || idObject != OBJID_WINDOW)
                {
                    return;
                }
                callback((WinEvents)evt);
            };
            var tid = GetWindowThreadProcessId(hWndTarget, out _);
            uint flags = WINEVENT_OUTOFCONTEXT;
            var builder = ImmutableArray.CreateBuilder<IntPtr>();
            foreach (var eventRange in eventRanges)
            {
                var h = SetWinEventHook(
                    (uint)eventRange.Min,
                    (uint)eventRange.Max,
                    IntPtr.Zero,
                    Proc,
                    0,
                    tid,
                    flags);
                if (h != IntPtr.Zero)
                {
                    builder.Add(h);
                }
            }
            var res = builder.ToImmutable();
            _logger.Error($"{nameof(SetHooks)} ended. Hooks: {HooksToString(res)}");
            return res;
        }

        public static void Unhook(IEnumerable<IntPtr>? hooks)
        {
            _logger.Debug($"{nameof(Unhook)} started. hooks: {HooksToString(hooks)}");
            if (hooks is not null)
            {
                foreach (var h in hooks)
                {
                    try
                    {
                        UnhookWinEvent(h);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, nameof(Unhook));
                    }
                }
            }
            _logger.Debug($"{nameof(Unhook)} ended.");
        }

        private static string HooksToString(IEnumerable<IntPtr>? hooks)
        {
            if (hooks is null)
            {
                return "(null)";
            }
            var strHooks = hooks.Select(h => $"0x{h:X}");
            var res = string.Join(",", strHooks);
            return res;
        }

        private delegate void WinEventDelegate(
            IntPtr hook,
            uint evt,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint thread,
            uint time);
        const uint WINEVENT_OUTOFCONTEXT = 0, WINEVENT_SKIPOWNPROCESS = 2;
        const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016, EVENT_SYSTEM_MINIMIZEEND = 0x0017;
        const uint EVENT_OBJECT_DESTROY = 0x8001, EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        const int OBJID_WINDOW = 0;

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(
            uint min,
            uint max,
            IntPtr mod,
            WinEventDelegate proc,
            uint pid,
            uint tid,
            uint flags);

        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);
    }
}
