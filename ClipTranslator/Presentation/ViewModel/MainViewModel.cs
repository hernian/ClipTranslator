using System.Collections.ObjectModel;
using ClipTranslator.UseCases;
using ClipTranslator.UseCases.Ports;
using ClipTranslator.UseCases.UseCases;
using ClipTranslator.Infrastructure;
using ClipTranslator.Platform.Site;
using ClipTranslator.Platform.Util;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Service;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTranslator.Presentation.ViewModel
{
    public class ConfigureSettingsRequiredEventArgs : EventArgs
    {
        public SettingsViewModel ViewModel { get; init; }
        public bool? Result { get; set; }
        public ConfigureSettingsRequiredEventArgs(SettingsViewModel viewModel)
        {
            this.ViewModel = viewModel;
        }
    }

    public partial class MainViewModel : ObservableObject, IAsyncDisposable
    {
        public event EventHandler<ConfigureSettingsRequiredEventArgs>? ConfigureSettingsRequried;
        public event EventHandler? CloseRequired;

        [ObservableProperty]
        private string _text;

        [ObservableProperty]
        private ObservableCollection<LanguageItem> _languageItems;

        [ObservableProperty]
        private LanguageItem? _selectedLanguageItem;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(
            nameof(CloseCommand),
            nameof(TranslateCommand),
            nameof(ConfigureSettingsCommand))]
        private bool _isTranslating;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(
            nameof(CloseCommand),
            nameof(TranslateCommand),
            nameof(ConfigureSettingsCommand))]
        private bool _isClosing;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(
            nameof(CloseCommand),
            nameof(TranslateCommand),
            nameof(ConfigureSettingsCommand))]
        private bool _isConfiguringSettings;

        private readonly TagLogger _logger = new(nameof(MainViewModel));
        private readonly IHotkeyService _hotkeyService;
        private readonly ISettingsService _settingsService;
        private readonly IWindowTrackerService _windowTrackerService;
        private readonly ITranslateTextUseCase _translateTextUseCase;

        public MainViewModel(
            IHotkeyService hotkeyService,
            ISettingsService settingsService,
            IWindowTrackerService windowTrackerService,
            ITranslateTextUseCase translateTextUseCase)
        {
            _hotkeyService = hotkeyService;
            _settingsService = settingsService;
            _windowTrackerService = windowTrackerService;
            _translateTextUseCase = translateTextUseCase;
            this.Text = string.Empty;
            this.LanguageItems = [
                new LanguageItem("日本語", "日本語"),
                new LanguageItem("英語", "英語")
                ];
            this.SelectedLanguageItem = this.LanguageItems[0];
        }

        public async ValueTask DisposeAsync()
        {
            // await _translateService.DisposeAsync();
        }

        [RelayCommand(CanExecute = nameof(CanTranslate))]
        private async Task TranslateAsync(CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started.");
            this.IsTranslating = true;
            try
            {
                await _translateTextUseCase.TranslateTextAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, $"Exception thrown in {nameof(TranslateAsync)}");
            }
            finally
            {
                this.IsTranslating = false;
                _logger.Debug($"{nameof(TranslateAsync)} ended.");
            }
        }

        private bool CanTranslate()
        {
            return !(this.IsClosing || this.IsTranslating || this.IsConfiguringSettings);
        }

        [RelayCommand(CanExecute = nameof(CanConfigureSettings))]
        private async Task ConfigureSettingsAsync()
        {
            _logger.Debug($"{nameof(ConfigureSettingsAsync)} started.");
            this.IsConfiguringSettings = true;
            try
            {
                var settingsViewModel = new SettingsViewModel(_settingsService.Current);
                var e = new ConfigureSettingsRequiredEventArgs(settingsViewModel);
                this.ConfigureSettingsRequried?.Invoke(this, e);
                if (e.Result == true)
                {
                    await _settingsService.SaveAsync();
                }
            }
            finally
            {
                this.IsConfiguringSettings = false;
                _logger.Debug($"{nameof(ConfigureSettingsAsync)} ended.");
            }
        }

        private bool CanConfigureSettings()
        {
            return !(this.IsClosing || this.IsTranslating || this.IsConfiguringSettings);
        }

        [RelayCommand]
        private async Task UpdateAsync()
        {
            _logger.Debug($"{nameof(UpdateAsync)} started.");
            await Task.Delay(1000);
            _logger.Debug($"{nameof(UpdateAsync)} ended.");
        }

        [RelayCommand(CanExecute = nameof(CanClose))]
        private async Task CloseAsync()
        {
            _logger.Debug($"{nameof(CloseAsync)} started. IsClosing: IsClosing: {this.IsClosing}");
            this.IsClosing = true;
            try
            {
#if False
                if (_translateService.IsBrowserBoundsChanged)
                {
                    _settingsService.Current.BrowserBounds = _translateService.BrowserBounds.Value;
                    await _settingsService.SaveAsync();
                }
                await _translateService.DisposeAsync();
#endif
            }
            finally
            {
                this.CloseRequired?.Invoke(this, EventArgs.Empty);
                _logger.Debug($"{nameof(CloseAsync)} ended.");
            }
        }

        private bool CanClose()
        {
            return !(this.IsClosing || this.IsTranslating || this.IsConfiguringSettings);
        }
    }
}
