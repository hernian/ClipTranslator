using System;
using System.Collections.Generic;
using System.Text;
using ClipTranslator.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipTranslator.Presentation.ViewModel
{
    public partial class MainViewModel : ObservableObject, IAsyncDisposable
    {
        private readonly TagLogger _logger = new(nameof(MainViewModel));
        private readonly IGeminiService _geminiService;
        public MainViewModel(IGeminiService geminiService)
        {
            _geminiService = geminiService;
        }

        public async ValueTask DisposeAsync()
        {
            await _geminiService.DisposeAsync();
        }

        [RelayCommand]
        private async Task TranslateAsync(string text, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started.");
            try
            {
                await _geminiService.TranslateAsync("こんにちは", "英語", ct);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, $"Exception thrown in {nameof(TranslateAsync)}");
            }
            _logger.Debug($"{nameof(TranslateAsync)} ended.");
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
