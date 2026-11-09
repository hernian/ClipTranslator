using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Playwright;

namespace ClipTranslator.Infrastructure
{
    public interface IGeminiService : IAsyncDisposable
    {
        Task TranslateAsync(string text, string langTo, CancellationToken ct);
    }
    public class GeminiService : IGeminiService
    {
        private const string GEMINI_URL = @"https://gemini.google.com/app?hl=ja";
        private readonly TagLogger _logger = new(nameof(GeminiService));
        private readonly IAppPathProvider _appPathProvider;
        private IPlaywright? _playwright;
        private IBrowserContext? _context;

        public GeminiService(IAppPathProvider appPathProvider)
        {
            _logger.Debug("ctor.");
            _appPathProvider = appPathProvider;
        }

        public async Task TranslateAsync(string text, string langTo, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started. text: {text}, langTo: {langTo}");
            var queryText = $"以下の文を{langTo}へ翻訳せよ\n{text}";
            if (_playwright is null)
            {
                _playwright = await Playwright.CreateAsync();
            }
            if (_context is null)
            {
                var profilePath = _appPathProvider.GetPath(PathDefinitions.CHROME_PROFILE);
                var title = Guid.NewGuid().ToString("N");
                var options = new BrowserTypeLaunchPersistentContextOptions
                {
                    Headless = false,
                    Channel = "chrome",
                    ViewportSize = ViewportSize.NoViewport,
                    ChromiumSandbox = true,
                    Args = [
                        $"--app=data:text/html,<title>{title}</title>"
                    ]
                };
                _context = await _playwright.Chromium.LaunchPersistentContextAsync(profilePath, options);
            }
            var page = _context.Pages.FirstOrDefault();
            if (page is null)
            {
                page = await _context.WaitForPageAsync();
            }
            var pageGotoOptions = new PageGotoOptions
            {
                WaitUntil = WaitUntilState.Load
            };
            var response = await page.GotoAsync(GEMINI_URL, pageGotoOptions);
            if (response is null || !response.Ok)
            {
                throw new InvalidOperationException($"{nameof(GeminiService)}. Error while going to {GEMINI_URL}");
            }
            await Task.Delay(100);
            var input = page.Locator(":focus");
            await input.WaitForAsync();
            await input.FillAsync(queryText);
            await input.PressAsync("Enter");
            _logger.Debug($"{nameof(TranslateAsync)} ended.");
        }

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            if (_context is not null)
            {
                await _context.DisposeAsync();
                _context = null;
            }
            _playwright?.Dispose();
            _playwright = null;
        }
    }
}
