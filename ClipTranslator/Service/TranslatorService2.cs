using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using ClipTranslator.Infrastructure;

namespace ClipTranslator.Service
{
    public class TranslateService2 : ITranslateService
    {
        private const string CHROME_PATH = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        private readonly TagLogger _logger = new(nameof(TranslateService2));
        private readonly ISettingsService _settingsService;
        private IntPtr _hWndChrome;
        public TranslateService2(ISettingsService settingService)
        {
            _logger.Debug("ctor started.");
            _settingsService = settingService;
            _logger.Debug("ctor ended.");
        }

        public async Task TranslateAsync(string text, string langTo, CancellationToken ct)
        {
            _logger.Debug($"{nameof(TranslateAsync)} started. langTo: {langTo}, text: {text}");
            await Task.Run(() => InnerTranslate(text, langTo, ct), ct);
            _logger.Debug($"{nameof(TranslateAsync)} ended.");
        }

        public ValueTask DisposeAsync()
        {
            _logger.Debug(nameof(DisposeAsync));
            return ValueTask.CompletedTask;
        }

        private async Task InnerTranslate(string text, string langTo, CancellationToken ct)
        {
            _logger.Debug($"{nameof(InnerTranslate)} started. langTo: {langTo}, text: {text}");
            var tw = new TimeoutWatcher(nameof(InnerTranslate), TimeSpan.FromSeconds(10));

            if (_hWndChrome != IntPtr.Zero && !WindowHelper.IsWindow(_hWndChrome))
            {
                _hWndChrome = IntPtr.Zero;
            }
            if (_hWndChrome == IntPtr.Zero)
            {
                _logger.Debug($"Starting Chorme browser...");
                _hWndChrome = await StartChromeAsync(tw, ct);
                _logger.Debug("Chorme browser started.");
            }
            var appSettings = _settingsService.Current;
            /*
            var swp = new SetWindowPosParam(
                ChangePosition: true,
                ChangeSize: true,
                X: appSettings.BrowserBounds.X,
                Y: appSettings.BrowserBounds.Y,
                Width: appSettings.BrowserBounds.Width,
                Height: appSettings.BrowserBounds.Height);
            WindowHelper.SetWindowPos(_hWndChrome, swp);
            */
            WindowHelper.SetWindowBounds(_hWndChrome, appSettings.BrowserBounds);

            _logger.Debug("Chorme window bring to foreground.");
            await SetForegroundAsync(_hWndChrome, tw, ct);
            _logger.Debug("Chrome window brought to foreground.");
            _logger.Debug("Get AutomationElement of Chrome window.");
            var window = AutomationElement.FromHandle(_hWndChrome);
            _logger.Debug("Find AutomationElement of Chrome.");
            var addrBar = FindAddressBar(window);
            _logger.Debug("Set focus to AddrsessBar.");
            await AutomationElementHelper.SetFocusAsync(addrBar, tw, ct);
            var url = _settingsService.Current.TranslatorUrl;
            _logger.Debug($"Set url to AddrsessBar. Url: {url}");
            AutomationElementHelper.SetText(addrBar, url);
            await Task.Delay(100, ct);
            _logger.Debug("Send RETURN key.");
            SendInputHelper.SendReturn();
            await Task.Delay(200, ct);
            var promptEdit = await WaitPromptEditReadyAsync(_hWndChrome, tw, ct);
            var promptText = $"以下の文を{langTo}へ翻訳せよ。\n{text}";
            /*
            var sw = Stopwatch.StartNew();
            await SetPromptTextAsync(_hWndChrome, promptText, tw, ct);
            _logger.Debug($"QuestionEdit has focus. Dration is {sw.Elapsed.TotalMilliseconds}[ms]");
            */
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Clipboard.SetText(promptText);
            });
            await Task.Delay(200, ct);
            SendInputHelper.SendControl(Key.V);
            await Task.Delay(200, ct);
            SendInputHelper.SendControlReturn();
#if False
            /*
                        _logger.Debug("Waiting for Chrome has focus.");
                        await WaitConditionAsync(_hWndChrome, IsNotEmpty, tw, ct);
                        _logger.Debug("Chrome had focus.");
                        await Task.Delay(1000, ct);
                        _logger.Debug("Send Ctrl+L.");
                        SendInputHelper.SendControl(Key.L);
                        _logger.Debug("Sent Ctrl+L.");
                        await Task.Delay(1000, ct);
                        _logger.Debug("Waigint for AddressBar has focus.");
                        var addressBar = await WaitConditionAsync(_hWndChrome, IsChromeAddressBar, tw, ct);
                        _logger.Debug("AddressBar had focus.");
                        _logger.Debug("Set URL in AddressBar.");
                        AutomationElementHelper.SetText(addressBar, _settingsService.Current.TranslatorUrl);
                        _logger.Debug("URL has set in AddressBar.");
                        await Task.Delay(100, ct);
                        _logger.Debug("Send RETURN.");
                        SendInputHelper.SendReturn();
                        _logger.Debug("Sent RETURN.");
            */
            /*
            _logger.Debug("Navigation delay started.");
            await Task.Delay(1000, ct);
            _logger.Debug("Navigation delay ended.");
            _logger.Debug("Waiting for Textedit.");
            var questionEdit = await WaitConditionAsync(_hWndChrome, IsAIQuestionEdit, tw, ct);
            _logger.Debug("Textedit has focus.");
            await Task.Delay(1000, ct);
            _logger.Debug("Set question text.");
            var questionText = $"以下の文を{langTo}へ翻訳せよ。\n{text}";
            AutomationElementHelper.SetText(questionEdit, questionText);
            _logger.Debug("Question text set.");
            */
            /*
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Clipboard.SetText(questionText);
            });
            await Task.Delay(10);
            SendInputHelper.SendControl(Key.V);
            */
            //SendInputHelper.SendReturn();
#endif
            _logger.Debug($"{nameof(InnerTranslate)} ended.");
        }

        private AutomationElement FindAddressBar(AutomationElement window)
        {
            _logger.Debug($"{nameof(FindAddressBar)} started.");
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.ClassNameProperty, "OmniboxViewViews"),
                new PropertyCondition(AutomationElement.NameProperty, "アドレス検索バー"));
            var addrBar = window.FindFirst(TreeScope.Descendants, condition);
            if (addrBar is null)
            {
                throw new InvalidOperationException("Filed to find AddressBar of Chrome.");
            }
            var controlType = addrBar.Current.ControlType;
            var name = addrBar.Current.Name;
            var valuePattern = default(ValuePattern);
            if (addrBar.TryGetCurrentPattern(ValuePattern.Pattern, out object? vt))
            {
                valuePattern = (ValuePattern)vt;
            }
            _logger.Debug($"  ControlType: {controlType.ProgrammaticName}, Name: {name}, ValuePattern: {valuePattern is not null}");
            _logger.Debug($"{nameof(FindAddressBar)} ended.");
            return addrBar;
        }

        private async Task<IntPtr> StartChromeAsync(TimeoutWatcher tw, CancellationToken ct)
        {
            var title = Guid.NewGuid().ToString("N");
            var psi = new ProcessStartInfo
            {
                FileName = CHROME_PATH,
                Arguments = $"--new-window --window-position=100,100 --window-size=1280,720 \"data:text/html,<title>{title}</title>\"",
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Normal
            };
            using var process = Process.Start(psi);
            while (true)
            {
                tw.ThrowIfTimedOut();
                ct.ThrowIfCancellationRequested();
                var hWndChrome = WindowHelper.FindWindowByTitleContains(title);
                if (hWndChrome != IntPtr.Zero)
                {
                    return hWndChrome;
                }
                await Task.Delay(100, ct);
            }
        }

        private async Task SetForegroundAsync(IntPtr hWnd, TimeoutWatcher tw, CancellationToken ct)
        {
            WindowHelper.SetForeground(hWnd);
            while (true)
            {
                tw.ThrowIfTimedOut();
                ct.ThrowIfCancellationRequested();
                var hWndFG = WindowHelper.GetForeground();
                if (hWndFG == hWnd)
                {
                    return;
                }
                await Task.Delay(100, ct);
            }
        }

        private async Task<AutomationElement> WaitConditionAsync(IntPtr hWnd, Func<ImmutableArray<AutomationElement>, bool> cond, TimeoutWatcher tw, CancellationToken ct)
        {
            while (true)
            {
                tw.ThrowIfTimedOut();
                ct.ThrowIfCancellationRequested();
                try
                {
                    var aePath = AutomationElementHelper.GetChachedPathToFocusedElement(hWnd);
                    if (cond(aePath))
                    {
                        return aePath[0];
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, nameof(WaitConditionAsync));
                }
                await Task.Delay(100, ct);
            }
        }

        private bool IsNotEmpty(ImmutableArray<AutomationElement> aePath)
        {
            if (aePath.Length == 0)
            {
                return false;
            }
            return true;
        }

        private bool IsChromeAddressBar(ImmutableArray<AutomationElement> aePath)
        {
            if (aePath.Length == 0)
            {
                return false;
            }
            if (aePath[0].Cached.ControlType != ControlType.Edit)
            {
                return false;
            }
            var aeToolBar = aePath.FirstOrDefault(ae => ae.Cached.ControlType == ControlType.ToolBar);
            if (aeToolBar is null)
            {
                return false;
            }
            return true;
        }

        private bool IsAIQuestionEdit(ImmutableArray<AutomationElement> aePath)
        {
            if (aePath.Length == 0)
            {
                return false;
            }
            if (aePath[0].Cached.ControlType != ControlType.Edit)
            {
                return false;
            }
            var aeDocument = aePath.FirstOrDefault(ae => ae.Cached.ControlType == ControlType.Document);
            if (aeDocument is null)
            {
                return false;
            }
            return true;
        }
        private bool IsGeminiPromptEdit(ImmutableArray<AutomationElement> aePath)
        {
            if (aePath.Length == 0)
            {
                return false;
            }
            if (aePath[0].Cached.ControlType != ControlType.Edit)
            {
                return false;
            }
            var element = aePath[0];
            if (element.Cached.ControlType != ControlType.Edit)
            {
                return false;
            }
            return element.Cached.Name == "Gemini へのプロンプトを入力";
        }

        private async Task<AutomationElement> WaitPromptEditReadyAsync(IntPtr hWnd, TimeoutWatcher tw, CancellationToken ct)
        {
            _logger.Debug($"{nameof(WaitPromptEditReadyAsync)} started.");
            var promptEdit = default(AutomationElement);
            // 最初に短い文字列を設定できるか確認する
            // ループ毎にフォーカスを持つAutomationElementを取得し直す
            // 確認ができたAutomationElementをpromptEditとする
            try
            {
                while (true)
                {
                    tw.ThrowIfTimedOut();
                    ct.ThrowIfCancellationRequested();
                    var aePath = AutomationElementHelper.GetChachedPathToFocusedElement(_hWndChrome);
                    if (IsGeminiPromptEdit(aePath))
                    {
                        promptEdit = aePath[0];
                        var r = AutomationElementHelper.SetTextWithCheck(promptEdit, "a");
                        if (r)
                        {
                            AutomationElementHelper.SetText(promptEdit, "");
                            return promptEdit;
                        }
                    }
                    await Task.Delay(100, ct);
                }
            }
            finally
            {
                _logger.Debug($"{nameof(WaitPromptEditReadyAsync)} ended.");
            }
        }
    }
}

