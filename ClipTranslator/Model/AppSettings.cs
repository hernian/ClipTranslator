using ClipTranslator.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;

namespace ClipTranslator.Infrastructure
{
    public partial class AppSettings : ObservableObject
    {
        public static readonly Hotkey DefaultHotkeyToJapan = new Hotkey(
            Alt: true, Control: true, Shift: false, Win: false, Key.J);
        public static readonly Hotkey DefaultHotkeyToEnglish = new Hotkey(
            Alt: true, Control: true, Shift: false, Win: false, Key.E);
        
        [ObservableProperty]
        private Hotkey _hotkeyToJapanese = DefaultHotkeyToJapan;

        [ObservableProperty]
        private Hotkey _hotkeyToEnglish = DefaultHotkeyToEnglish;
    }
}
