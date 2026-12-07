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
        private Hotkey? _hotkey;

        [ObservableProperty]
        private ObservableCollection<TranslatorItem> _translatorItems = new ObservableCollection<TranslatorItem>(TranslatorItemDefinitions.ITEMS);

        [ObservableProperty]
        private TranslatorItem? _selectedTranslatorItem;
        private readonly TagLogger _logger = new(nameof(SettingsViewModel));
        private readonly AppSettings _appSettings;


        public SettingsViewModel(AppSettings appSettings)
        {
            _logger.Debug("ctor started.");
            _appSettings = appSettings;
            _hotkey = appSettings.Hotkey;
            this.SelectedTranslatorItem = TranslatorItemDefinitions.ITEMS.FirstOrDefault(ti =>
                ti.Id == appSettings.TranslatorSite) ?? TranslatorItemDefinitions.DEFAULT;
            _logger.Debug("ctor ended.");
        }

        [RelayCommand]
        private void Accept()
        {
            _logger.Debug($"{nameof(Accept)} started.");
            _appSettings.Hotkey = this.Hotkey;
            _appSettings.TranslatorSite = this.SelectedTranslatorItem?.Id ?? AppSettings.DEFAULT_TRANLATOR_SITE;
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
