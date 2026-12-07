using System.Windows.Automation;
using System.Windows.Input;
using ClipTranslator.UseCases;
using ClipTranslator.Infrastructure;
using ClipTranslator.Platform.Browser;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;

namespace ClipTranslator.Platform.Site.Gemini
{
    public class GeminiClient : ITranslationClient
    {
        public const string TAG = "Gemini";
        private const string GEMINI_URL = "https://gemini.google.com/app";

        private readonly TagLogger _logger = new(nameof(GeminiClient));
        private readonly ISettingsService _settingsService;
        private readonly IClipboardService _clipboardService;

        public GeminiClient(
            ISettingsService settingsService,
            IClipboardService clipboardService)
        {
            _settingsService = settingsService;
            _clipboardService = clipboardService;
        }

        public async Task TranslateTextAsync(IBrowser browser, string text, string lang, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateTextAsync)} started.");
            var documentElement = await browser.NavigateToAsync(GEMINI_URL, ct);
            _logger.Debug($"Document name: {documentElement.GetCurrentPropertyValue(AutomationElement.NameProperty)}");
            var promptElement = await WaitPromptEditReadyAsync(documentElement, ct);
            var promptText = $"以下の文を{lang}へ翻訳せよ。\n{text}";
            await _clipboardService.SetTextAsync(promptText, ct);
            await Task.Delay(200, ct);
            SendInputHelper.SendControl(Key.V);
            await Task.Delay(200, ct);
            SendInputHelper.SendReturn(control: true);
            _logger.Debug($"{nameof(TranslateTextAsync)} ended.");
        }

        private async Task<AutomationElement> WaitPromptEditReadyAsync(AutomationElement documentElement, CancellationToken ct)
        {
            _logger.Debug($"{nameof(WaitPromptEditReadyAsync)} started.");
            try
            {
                int i = 0;
                while (true)
                {
                    i++;
                    if (i >= 10)
                    {
                        throw new InvalidOperationException("retry over.");
                    }
                    ct.ThrowIfCancellationRequested();
                    _logger.Debug($"retry: {i}");
                    var elementPath = AutomationElementHelper.GetCachedPathToFocusedElement(documentElement);
                    var promptElement = elementPath.FirstOrDefault(IsGeminiPromptEdit);
                    if (promptElement is not null)
                    {
                        return promptElement;
                    }
                    await Task.Delay(100, ct);
                }
            }
            finally
            {
                _logger.Debug($"{nameof(WaitPromptEditReadyAsync)} ended.");
            }
        }

        private bool IsGeminiPromptEdit(AutomationElement element)
        {
            _logger.Debug($"{nameof(IsGeminiPromptEdit)}. ControlType: {element.Cached.ControlType}, Name: {element.Cached.Name}");
            if (element.Cached.ControlType != ControlType.Edit)
            {
                _logger.Debug($"{nameof(IsGeminiPromptEdit)}. ControlType: {element.Cached.ControlType}, Name: {element.Cached.Name}, result: false");
                return false;
            }
            if (element.Cached.Name != "Gemini へのプロンプトを入力")
            {
                _logger.Debug($"{nameof(IsGeminiPromptEdit)}. ControlType: {element.Cached.ControlType}, Name: {element.Cached.Name}, result: false");
                return false;
            }
            _logger.Debug($"{nameof(IsGeminiPromptEdit)}. ControlType: {element.Cached.ControlType}, Name: {element.Cached.Name}, result: true");
            return true;
        }
    }
}
