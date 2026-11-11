using System.Windows.Input;

namespace ClipTranslator.Infrastructure
{
    public record Hotkey(bool Alt, bool Control, bool Shift, bool Win, Key Key)
    {
        public static readonly Hotkey Default = new Hotkey(Alt: true, Control: true, Shift: false, Win: false, Key.T);

        /// <summary>
        /// 修飾キーの組み合わせが有効かどうかを検証します。
        /// 少なくとも1つの修飾キーが必要です。
        /// </summary>
        public static bool Validate(bool alt, bool control, bool shift, bool win)
        {
            return alt || control || shift || win;
        }

        /// <summary>
        /// HotKeyの修飾キーの組み合わせが有効かどうかを検証します。
        /// 少なくとも1つの修飾キーが必要です。
        /// </summary>
        public static bool Validate(Hotkey hotKey)
            => Validate(hotKey.Alt, hotKey.Control, hotKey.Shift, hotKey.Win);

        public override string ToString()
        {
            return $"HotKey(Alt: {Alt}, Control: {Control}, Shift: {Shift}, Win: {Win}, Key: {Key})";
        }
    }
}
