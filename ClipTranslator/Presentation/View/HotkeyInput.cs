using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClipTranslator.Model;

namespace ClipTranslator.Presentation.View
{
    /// <summary>
    /// ユーザーがキー入力でHotkeyを指定するコントロール。
    /// </summary>
    public class HotkeyInput : TextBox
    {
        public static readonly DependencyProperty HotkeyProperty =
            DependencyProperty.Register(
                nameof(Hotkey),
                typeof(Hotkey),
                typeof(HotkeyInput),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnHotkeyChanged));

        public Hotkey? Hotkey
        {
            get => (Hotkey?)GetValue(HotkeyProperty);
            set => SetValue(HotkeyProperty, value);
        }

        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public HotkeyInput()
        {
            IsReadOnly = true;
            IsReadOnlyCaretVisible = false;
            IsUndoEnabled = false;
            ContextMenu = null;
            InputMethod.SetIsInputMethodEnabled(this, false);
            UpdateText();
        }

        private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((HotkeyInput)d).UpdateText();

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            e.Handled = true;

            var key = e.Key == Key.System ? e.SystemKey : e.Key;

            if (key is Key.Tab)
            {
                e.Handled = false;
                return;
            }

            if (key is Key.Back or Key.Delete && Keyboard.Modifiers == ModifierKeys.None)
            {
                Hotkey = null;
                return;
            }

            if (key is Key.None or Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
                or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin
                or Key.DeadCharProcessed or Key.ImeProcessed)
            {
                return;
            }

            var modifiers = Keyboard.Modifiers;
            var alt = modifiers.HasFlag(ModifierKeys.Alt);
            var ctrl = modifiers.HasFlag(ModifierKeys.Control);
            var shift = modifiers.HasFlag(ModifierKeys.Shift);
            var win = modifiers.HasFlag(ModifierKeys.Windows)
                || Keyboard.IsKeyDown(Key.LWin)
                || Keyboard.IsKeyDown(Key.RWin)
                || (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0
                || (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

            if (!Hotkey.Validate(alt, ctrl, shift, win))
            {
                return;
            }

            Hotkey = new Hotkey(alt, ctrl, shift, win, key);
        }

        private void UpdateText()
        {
            var hotkey = Hotkey;
            if (hotkey is null)
            {
                Text = string.Empty;
                return;
            }

            var parts = new List<string>();
            if (hotkey.Control) parts.Add("Ctrl");
            if (hotkey.Alt) parts.Add("Alt");
            if (hotkey.Shift) parts.Add("Shift");
            if (hotkey.Win) parts.Add("Win");
            parts.Add(hotkey.Key.ToString());
            Text = string.Join(" + ", parts);
        }
    }
}
