using ClipTranslator.Platform.Site.Gemini;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;

namespace ClipTranslator.Platform.Site
{
    public class TranslationClientResolver : ITranslationClientResolver
    {
        private readonly ISettingsService _settingsService;
        private readonly IClipboardService _clipboardService;
        public TranslationClientResolver(
            ISettingsService settingsService,
            IClipboardService clipboardService)
        {
            _settingsService = settingsService;
            _clipboardService = clipboardService;
        }

        public ITranslationClient Resolve()
        {
            var tag = _settingsService.Current.TranslatorSite;
            var translationClient = tag switch
            {
                GeminiClient.TAG => new GeminiClient(_settingsService, _clipboardService),
                _ => throw new InvalidOperationException($"Unknown TranslatorClient. tag: {tag}")
            };
            return translationClient;
        }
    }
}
