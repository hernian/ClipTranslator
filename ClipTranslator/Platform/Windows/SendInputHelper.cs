using System.Runtime.InteropServices;
using System.Windows.Input;

namespace ClipTranslator.Platform.Windows
{
    public static class SendInputHelper
    {
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const ushort VK_RETURN = 0x0d;
        private const ushort VK_LWIN = 0x5b;
        private const ushort VK_CONTROL = 0x11;
        private const ushort VK_MENU = 0x12;
        private const ushort VK_SHIFT = 0x10;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public nint dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public nint dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
        private static INPUT CreateKey(ushort vk, ushort scan, uint flags) => new()
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags }
            }
        };
        public static void SendText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            var inputs = new INPUT[text.Length * 2];
            for (int i = 0; i < text.Length; i++)
            {
                inputs[i * 2] = CreateKey(0, text[i], KEYEVENTF_UNICODE);
                inputs[i * 2 + 1] = CreateKey(0, text[i], KEYEVENTF_UNICODE | KEYEVENTF_KEYUP);
            }
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }

        public static void SendControl(Key key)
        {
            ushort vk = (ushort)KeyInterop.VirtualKeyFromKey(key);
            var inputs = new[]
            {
                CreateKey(VK_CONTROL, 0, 0),
                CreateKey(vk, 0, 0),
                CreateKey(vk, 0, KEYEVENTF_KEYUP),
                CreateKey(VK_CONTROL, 0, KEYEVENTF_KEYUP),
            };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }

        public static void SendReturn(bool win = false, bool control = false, bool alt = false, bool shift = false)
        {
            var list = new List<INPUT>();
            if (win)
                list.Add(CreateKey(VK_LWIN, 0, 0));
            if (control)
                list.Add(CreateKey(VK_CONTROL, 0, 0));
            if (alt)
                list.Add(CreateKey(VK_MENU, 0, 0));
            if (shift)
                list.Add(CreateKey(VK_SHIFT, 0, 0));
            list.Add(CreateKey(VK_RETURN, 0, 0));
            list.Add(CreateKey(VK_RETURN, 0, KEYEVENTF_KEYUP));
            if (shift)
                list.Add(CreateKey(VK_SHIFT, 0, KEYEVENTF_KEYUP));
            if (alt)
                list.Add(CreateKey(VK_MENU, 0, KEYEVENTF_KEYUP));
            if (control)
                list.Add(CreateKey(VK_CONTROL, 0, KEYEVENTF_KEYUP));
            if (win)
                list.Add(CreateKey(VK_LWIN, 0, KEYEVENTF_KEYUP));

            var inputs = list.ToArray();
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }

        public static void SendControlReturn()
        {
            var inputs = new[]
            {
                CreateKey(VK_CONTROL, 0, 0),
                CreateKey(VK_RETURN, 0, 0),
                CreateKey(VK_RETURN, 0, KEYEVENTF_KEYUP),
                CreateKey(VK_CONTROL, 0, KEYEVENTF_KEYUP),
            };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }
    }
}
