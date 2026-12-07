using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;
using System.Windows;
using ClipTranslator.Platform.Windows;

namespace ClipTranslator.Model
{
    public partial class AppSettings : ObservableObject
    {
        public static readonly Hotkey DefaultHotkey = new Hotkey(
            Alt: true, Control: true, Shift: false, Win: false, Key.J);

        public const string DEFAULT_LANG = "日本語";
        public const string DEFAULT_BROWSER = "Chrome";
        public const string DEFAULT_TRANLATOR_SITE = "Gemini";

        [ObservableProperty]
        private Hotkey? _hotkey = DefaultHotkey;

        [ObservableProperty]
        private string _lang = DEFAULT_LANG;

        [ObservableProperty]
        private string _browser = DEFAULT_BROWSER;

        [ObservableProperty]
        private string _translatorSite = DEFAULT_TRANLATOR_SITE;

        [ObservableProperty]
        private WindowPlacement? _browserWindowPlacement;
    }
}
