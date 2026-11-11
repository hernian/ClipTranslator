using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using ClipTranslator.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTranslator.Presentation.ViewModel
{
    public partial class MainViewModel : ObservableObject, IAsyncDisposable
    {
        [ObservableProperty]
        private string _text;

        [ObservableProperty]
        private ObservableCollection<LanguageItem> _languageItems;

        [ObservableProperty]
        private LanguageItem? _selectedLanguageItem;

        private readonly TagLogger _logger = new(nameof(MainViewModel));
        private readonly IGeminiService _geminiService;
        private readonly IHotkeyService _hotkeyService;

        public MainViewModel(IGeminiService geminiService, IHotkeyService hotkeyService)
        {
            _geminiService = geminiService;
            _hotkeyService = hotkeyService;
            this.Text = string.Empty;
            this.LanguageItems = [
                new LanguageItem("日本語", "日本語"),
                new LanguageItem("英語", "英語")
                ];
            this.SelectedLanguageItem = this.LanguageItems[0];
        }

        public async ValueTask DisposeAsync()
        {
            await _geminiService.DisposeAsync();
        }

        [RelayCommand]
        private async Task TranslateAsync(string languageTo, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started.");
            try
            {
                await _geminiService.TranslateAsync(this.Text, languageTo, ct);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, $"Exception thrown in {nameof(TranslateAsync)}");
            }
            _logger.Debug($"{nameof(TranslateAsync)} ended.");
        }

        [RelayCommand]
        private async Task UpdateAsync()
        {
            _logger.Debug($"{nameof(UpdateAsync)} started.");
            await Task.Delay(1000);
            _logger.Debug($"{nameof(UpdateAsync)} ended.");
        }

        public async Task CloseAsync()
        {
            _logger.Debug($"{nameof(CloseAsync)} requested.");
            await Task.Yield();
            _logger.Debug($"{nameof(CloseAsync)} started.");
            _logger.Debug($"{nameof(CloseAsync)} ended.");
        }
    }
}
