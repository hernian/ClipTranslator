using ClipTranslator.Infrastructure;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;

namespace ClipTranslator.UseCases.UseCases
{
    public interface ITranslateTextUseCase
    {
        Task TranslateTextAsync(CancellationToken ct);
    }

    public class TranslateTextUseCase : ITranslateTextUseCase
    {
        private const int TRANSLATION_TIMEOUT_SEC = 10;
        private readonly TagLogger _logger = new(nameof(TranslateTextUseCase));
        private readonly ISettingsService _settingsService;
        private readonly ITextCaptor _textCaptor;
        private readonly IBrowserResolver _browserResolver;
        private readonly ITranslationClientResolver _translationClientResolver;

        public TranslateTextUseCase(
            ISettingsService settingsService,
            ITextCaptor textCaptor,
            IBrowserResolver browserResolver,
            ITranslationClientResolver translationClientResolver
            )
        {
            _settingsService = settingsService;
            _textCaptor = textCaptor;
            _browserResolver = browserResolver;
            _translationClientResolver = translationClientResolver;
        }

        public Task TranslateTextAsync(CancellationToken cmdCt)
        {
            _logger.Debug($"{nameof(TranslateTextAsync)} started.");
            try
            {
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TRANSLATION_TIMEOUT_SEC));
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cmdCt, timeoutCts.Token);
                var ct = linkedCts.Token;
                return Task.Run(() => InnerTranslateText(ct), ct);
            }
            finally
            {
                _logger.Debug($"{nameof(TranslateTextAsync)} ended.");
            }
        }
        
        private async Task InnerTranslateText(CancellationToken ct)
        {
            _logger.Debug($"{nameof(InnerTranslateText)} started.");

            ct.ThrowIfCancellationRequested();
            var text = await _textCaptor.CaptureTextAsync(ct);
            if (!string.IsNullOrWhiteSpace(text))
            {
                var browser = _browserResolver.Resolve();
                await browser.EnsureBrowserOpenAsync(ct);
                var translationClient = _translationClientResolver.Resolve();
                var lang = _settingsService.Current.Lang;
                await translationClient.TranslateTextAsync(browser, text, lang, ct);
            }
            else
            {
                _logger.Debug("No texts captured.");
            }

            _logger.Debug($"{nameof(InnerTranslateText)} ended.");
        }
    }
}
