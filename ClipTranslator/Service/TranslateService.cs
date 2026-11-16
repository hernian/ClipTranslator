using Microsoft.Playwright;
using System.IO;
using System.Diagnostics;
using ClipTranslator.Model;
using ClipTranslator.Infrastructure;

namespace ClipTranslator.Service
{
    public interface ITranslateService : IAsyncDisposable
    {
        Task TranslateAsync(string text, string langTo, CancellationToken ct);
    }
    public class TranslateService : ITranslateService
    {
        private const string CHROME_PATH = @"C:\Program Files\Google\Chrome\Application\chrome.exe";

        private const string GEMINI_URL = @"https://gemini.google.com/app?hl=ja";
        private const string CHATGPT_URL = @"https://chatgpt.com/ja-JP/";

        private readonly TagLogger _logger = new(nameof(TranslateService));
        private readonly IAppPathProvider _appPathProvider;
        private readonly ISettingsService _settingsService;
        private IPlaywright? _playwright;
        private bool _browserDisconnected;
        private IBrowser? _browser;

        public TranslateService(IAppPathProvider appPathProvider, ISettingsService settingsService)
        {
            _logger.Debug("ctor.");
            _appPathProvider = appPathProvider;
            _settingsService = settingsService;
        }

        public async Task TranslateAsync(string text, string langTo, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started. text: {text}, langTo: {langTo}");
            const int TIMEOUT_SECS = 10;
            var tw = new TimeoutWatcher("TranslateAsync", TimeSpan.FromSeconds(TIMEOUT_SECS));
            var queryText = $"以下の文を{langTo}へ翻訳せよ\n{text}";
            if (_playwright is null)
            {
                _playwright = await Playwright.CreateAsync();
            }
            if (_browserDisconnected)
            {
                if (_browser is not null)
                {
                    try
                    {
                        await _browser.DisposeAsync();
                    }
                    catch
                    {
                        // クリーンアップ処理中の例外なので無視する
                    }
                    _browser = null;
                }
            }
            if (_browser is null)
            {
                _browserDisconnected = false;
                var profilePath = _appPathProvider.GetPath(PathDefinitions.CHROME_PROFILE);
                var activePortPath = Path.Combine(profilePath, "DevToolsActivePort");
                File.Delete(activePortPath);
                StartChrome(profilePath);
                var cdpEndpoint = await ReadCDPEndpointAsync(activePortPath, tw, ct);
                _logger.Debug($"Chrome debugging endpoint: {cdpEndpoint}");
                _browser = await ConnectCDPAsync(cdpEndpoint, tw, ct);
                _browser.Disconnected += Browser_Disconnected;
            }
            var context = _browser.Contexts[0];
            var page = context.Pages.FirstOrDefault();
            if (page is null)
            {
                page = await context.WaitForPageAsync();
            }
            var pageGotoOptions = new PageGotoOptions
            {
                WaitUntil = WaitUntilState.Load
            };
            var url = _settingsService.Current.TranslatorUrl;
            var response = await page.GotoAsync(url, pageGotoOptions);
            if (response is null || !response.Ok)
            {
                throw new InvalidOperationException($"{nameof(TranslateService)}. Error while going to {url}");
            }
            var input = page.Locator(":focus");
            await input.WaitForAsync();
            await input.FillAsync(queryText);
            await input.PressAsync("Enter");
            _logger.Debug($"{nameof(TranslateAsync)} ended.");
        }

        private void Browser_Disconnected(object? sender, IBrowser e)
        {
            _logger.Debug($"{nameof(Browser_Disconnected)}");
            _browserDisconnected = true;
        }

        private void StartChrome(string profileDir)
        {
            var spi = new ProcessStartInfo
            {
                FileName = CHROME_PATH,
                Arguments = $"--remote-debugging-port=0 --user-data-dir=\"{profileDir}\"",
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Normal
            };
            using var process = Process.Start(spi);
            if (process == null)
            {
                throw new InvalidOperationException($"{nameof(StartChrome)} Faild to start chrome. {CHROME_PATH}");
            }
        }

        private async Task<string> ReadCDPEndpointAsync(string devToolsActivePortPath, TimeoutWatcher tw, CancellationToken ct)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                tw.ThrowIfTimedOut();
                try
                {
                    if (File.Exists(devToolsActivePortPath))
                    {
                        var lines = File.ReadAllLines(devToolsActivePortPath);
                        if (lines.Length >= 2)
                        {
                            var port = lines[0].Trim();
                            var wsPath = lines[1].Trim();
                            var cdpEndpoint = $"ws://127.0.0.1:{port}{wsPath}";
                            return cdpEndpoint;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Exception thrown while ReadActivePortAsync.");
                }
                await Task.Delay(100, ct);
            }
        }

        private async Task<IBrowser> ConnectCDPAsync(string cdpEndpoint, TimeoutWatcher tw, CancellationToken ct)
        {
            if (_playwright is null)
            {
                throw new InvalidOperationException("Conditions required to invoke ConnectCDPAsync are not met.");
            }
            while (true)
            {
                tw.ThrowIfTimedOut();
                ct.ThrowIfCancellationRequested();
                try
                {
                    var browser = await _playwright.Chromium.ConnectOverCDPAsync(cdpEndpoint);
                    return browser;
                }
                catch
                {
                    // エラー前提でリトライするところなので、ログ等は不要
                }
                await Task.Delay(100, ct);
            }
        }

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            if (_browser is not null)
            {
                var context = _browser.Contexts.FirstOrDefault();
                if (context is not null)
                {
                    var page = context.Pages.FirstOrDefault();
                    if (page is not null)
                    {
                        await page.CloseAsync();
                    }
                }
                await _browser.DisposeAsync();
                _browser = null;
            }
            _playwright?.Dispose();
            _playwright = null;
        }
    }
}
