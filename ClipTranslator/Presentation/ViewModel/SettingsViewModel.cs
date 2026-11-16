using CommunityToolkit.Mvvm.ComponentModel;
using ClipTranslator.Model;
using ClipTranslator.Service;
using ClipTranslator.Infrastructure;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Markup;

namespace ClipTranslator.Presentation.ViewModel
{
    public partial class SettingsViewModel : ObservableObject
    {
        public EventHandler<AcceptedEventArgs>? Accepted;

        [ObservableProperty]
        private Hotkey? _hotkeyToJapanese;

        [ObservableProperty]
        private Hotkey? _hotkeyToEnglish;

        [ObservableProperty]
        private ObservableCollection<TranslatorItem> _translatorItems = [
                TranslatorItemDefinitions.CHATGPT,
                TranslatorItemDefinitions.CLAUDE,
                TranslatorItemDefinitions.GEMINI,
                TranslatorItemDefinitions.GROK,
            ];
        [ObservableProperty]
        private TranslatorItem? _selectedTranslatorItem;
        private readonly TagLogger _logger = new(nameof(SettingsViewModel));
        private readonly AppSettings _appSettings;


        public SettingsViewModel(AppSettings appSettings)
        {
            _logger.Debug("ctor started.");
            _appSettings = appSettings;
            _hotkeyToJapanese = appSettings.HotkeyToJapanese;
            _hotkeyToEnglish = appSettings.HotkeyToEnglish;
            this.SelectedTranslatorItem = this.TranslatorItems.FirstOrDefault(ti =>
                ti.Url == appSettings.TranslatorUrl) ?? TranslatorItemDefinitions.DEFAULT;
            _logger.Debug("ctor ended.");
        }

        [RelayCommand]
        private void Accept()
        {
            _logger.Debug($"{nameof(Accept)} started.");
            _appSettings.HotkeyToJapanese = this.HotkeyToJapanese;
            _appSettings.HotkeyToEnglish = this.HotkeyToEnglish;
            _appSettings.TranslatorUrl = this.SelectedTranslatorItem?.Url ?? TranslatorItemDefinitions.DEFAULT.Url;
            var e = new AcceptedEventArgs(true);
            this.Accepted?.Invoke(this, e);
            _logger.Debug($"{nameof(Accept)} ended.");
        }

        [RelayCommand]
        private void Cancel()
        {
            _logger.Debug($"{nameof(Cancel)} started.");
            var e = new AcceptedEventArgs(false);
            this.Accepted?.Invoke(this, e);
            _logger.Debug($"{nameof(Cancel)} ended.");
        }
    }
}
