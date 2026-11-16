using ClipTranslator.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;
using System.Drawing;

namespace ClipTranslator.Infrastructure
{
    public partial class AppSettings : ObservableObject
    {
        public static readonly Hotkey DefaultHotkeyToJapan = new Hotkey(
            Alt: true, Control: true, Shift: false, Win: false, Key.J);
        public static readonly Hotkey DefaultHotkeyToEnglish = new Hotkey(
            Alt: true, Control: true, Shift: false, Win: false, Key.E);

        public static readonly Rectangle DefaultBrowserBounds = new Rectangle(100, 100, 1280, 720);

        [ObservableProperty]
        private Hotkey? _hotkeyToJapanese = DefaultHotkeyToJapan;

        [ObservableProperty]
        private Hotkey? _hotkeyToEnglish = DefaultHotkeyToEnglish;

        [ObservableProperty]
        private string _translatorUrl = TranslatorItemDefinitions.DEFAULT.Url;

        [ObservableProperty]
        private Rectangle _browserBounds = DefaultBrowserBounds;
    }
}
