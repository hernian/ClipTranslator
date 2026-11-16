using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Media.Media3D;
using static System.Net.Mime.MediaTypeNames;

namespace ClipTranslator.Infrastructure
{
    public static class AutomationElementHelper
    {
        private static readonly TagLogger _logger = new(nameof(AutomationElementHelper));

        public static ImmutableArray<AutomationElement> GetChachedPathToFocusedElement(IntPtr hWnd)
        {
            _logger.Debug($"{nameof(GetChachedPathToFocusedElement)} started.");
            try
            {
                var cacheRequest = new CacheRequest();
                cacheRequest.Add(AutomationElement.ControlTypeProperty);
                cacheRequest.Add(AutomationElement.ClassNameProperty);
                cacheRequest.Add(AutomationElement.NameProperty);
                cacheRequest.AutomationElementMode = AutomationElementMode.Full;
                using (cacheRequest.Activate())
                {
                    var root = AutomationElement.FromHandle(hWnd);
                    var focused = AutomationElement.FocusedElement;
                    if (root is null || focused is null)
                    {
                        return ImmutableArray<AutomationElement>.Empty;
                    }
                    var path = new List<AutomationElement>();
                    var walker = TreeWalker.ContentViewWalker;
                    try
                    {
                        for (var current = focused; current is not null; current = walker.GetParent(current, cacheRequest))
                        {
                            _logger.Debug($"{current.Cached.ControlType.ProgrammaticName}, {current.Cached.ClassName}, {current.Cached.Name}");
                            path.Add(current);
                            if (Automation.Compare(current, root))
                            {
                                return path.ToImmutableArray();
                            }
                        }
                    }
                    catch (ElementNotAvailableException) { }
                }
                return ImmutableArray<AutomationElement>.Empty;
            }
            finally
            {
                _logger.Debug($"{nameof(GetChachedPathToFocusedElement)} ended.");
            }
        }

        public static string? FindSelectedTextInForegroundWindow()
        {
            var hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero)
            {
                return null;
            }
            var res = FindSelectedText(hWnd);
            return res;
        }

        public static string? FindSelectedText(IntPtr hWnd)
        {
            var root = AutomationElement.FromHandle(hWnd);
            var condition = new AndCondition(
                new PropertyCondition(
                    AutomationElement.ControlTypeProperty,
                    ControlType.Document),
                new PropertyCondition(
                    AutomationElement.AutomationIdProperty,
                    "RootWebArea"),
                new PropertyCondition(
                    AutomationElement.IsTextPatternAvailableProperty,
                    true));

            var list = new List<string>();
            var documents = root.FindAll(TreeScope.Descendants, condition);
            foreach (AutomationElement element in documents)
            {
                try
                {
                    var pattern = (TextPattern)element.GetCurrentPattern(TextPattern.Pattern);
                    foreach (var range in pattern.GetSelection())
                    {
                        var text = range.GetText(-1);
                        if (!string.IsNullOrEmpty(text))
                        {
                            var controlType = element.Current.ControlType.ProgrammaticName;
                            var name = element.Current.Name;
                            var automationId = element.Current.AutomationId;
                            _logger.Debug($"Find Selected: ControlType: {controlType}, Name: {name}, AutomationId: {automationId}, Text: {text}");
                            return text;
                        }
                    }
                }
                catch (ElementNotAvailableException) { }
                catch (InvalidOperationException) { }
            }
            return null;
        }

        public static async Task SetFocusAsync(AutomationElement element, TimeoutWatcher tw, CancellationToken ct)
        {
            while (true)
            {
                tw.ThrowIfTimedOut();
                ct.ThrowIfCancellationRequested();
                element.SetFocus();
                await Task.Delay(10, ct);
                var r = element.Current.HasKeyboardFocus;
                if (r)
                {
                    return;
                }
                await Task.Delay(100, ct);
            }
        }

        public static void SetText(AutomationElement element, string text)
        {
            _logger.Debug($"{nameof(SetText)} started.");
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out object? vp))
            {
                var valuePattern = (ValuePattern)vp;
                valuePattern.SetValue(text);
                var actualText = valuePattern.Current.Value;
                _logger.Debug($"  actual: {actualText}, expect: {text}");
            }
            _logger.Debug($"{nameof(SetText)} ended.");
        }

        public static bool SetTextWithCheck(AutomationElement element, string setText)
        {
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out object? vp))
            {
                var valuePattern = (ValuePattern)vp;
                valuePattern.SetValue(setText);
                var actualText = valuePattern.Current.Value;
                return actualText == setText;
            }
            return false;
        }

        public static async Task SetTextAsync(AutomationElement ae, string text, TimeoutWatcher tw, CancellationToken ct)
        {
            _logger.Debug($"{nameof(SetTextAsync)} started");
            try
            {
                int count = 0;
                while (true)
                {
                    count++;
                    tw.ThrowIfTimedOut();
                    ct.ThrowIfCancellationRequested();
                    if (ae.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern))
                    {
                        var valuePattern = (ValuePattern)pattern;
                        valuePattern.SetValue(text);
                        var test = valuePattern.Current.Value;
                        if (test == text)
                        {
                            return;
                        }
                        _logger.Debug($"test#{count}: set: {text}, get: {test}");
                    }
                    else
                    {
                        _logger.Debug($"test#{count}: AutomationElement doesn't have ValuePattern");
                    }
                    await Task.Delay(100, ct);
                }
            }
            finally
            {
                _logger.Debug($"{nameof(SetTextAsync)} ended.");
            }
        }

        public static string? GetText(AutomationElement ae)
        {
            if (ae.TryGetCachedPattern(ValuePattern.Pattern, out object? vp))
            {
                var valuePattern = (ValuePattern)vp;
                return valuePattern.Current.Value;
            }
            if (ae.TryGetCurrentPattern(TextPattern.Pattern, out object? tp))
            {
                var textPattern = (TextPattern)tp;
                return textPattern.DocumentRange.GetText(-1);
            }
            return null;
        }

        public static string? GetSelectedTextFromForeground()
        {
            _logger.Debug($"{nameof(GetSelectedTextFromForeground)} started.");
            try
            {
                // フォアグラウンドウィンドウを取得
                IntPtr hwnd = GetForegroundWindow();
                _logger.Debug($"ForegroundWindow: 0x{hwnd:X08}");
                if (hwnd == IntPtr.Zero)
                    return null;

                AutomationElement root = AutomationElement.FromHandle(hwnd);
                if (root == null)
                {
                    _logger.Debug("AutomationElement.FromHandle returned null.");
                    return null;
                }

                // TextPatternをサポートする要素を探す
                var condition = new PropertyCondition(
                    AutomationElement.IsTextPatternAvailableProperty, true);

                AutomationElement textElement = root.FindFirst(
                    TreeScope.Descendants, condition);

                if (textElement == null)
                {
                    _logger.Debug("textElement is null.");
                    return null;
                }

                // TextPatternを取得
                if (!textElement.TryGetCurrentPattern(
                        TextPattern.Pattern, out object patternObj))
                {
                    _logger.Debug("textElement.TryGetCurrentPattern returned null.");
                    return null;
                }

                var textPattern = patternObj as TextPattern;
                if (textPattern == null)
                {
                    _logger.Debug("textPattern is null");
                    return null;
                }

                // 選択範囲を取得
                TextPatternRange[] selections = textPattern.GetSelection();
                if (selections == null)
                {
                    _logger.Debug("selection is null.");
                }
                else
                {
                    _logger.Debug($"selection.Length : {selections.Length}");
                }
                if (selections == null || selections.Length == 0)
                {
                    return null;
                }
                {
                    var i = 0;
                    foreach (var sel in selections)
                    {
                        _logger.Debug($"selections[{i}]: {sel.GetText(-1)}");
                        i++;
                    }
                }
                // 最初の選択範囲のテキストを返す（複数選択がある場合は結合も可能）
                return selections[0].GetText(-1);  // -1 = 全テキスト
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, nameof(AutomationElementHelper));
                return null;
            }
            finally
            {
                _logger.Debug($"{nameof(GetSelectedTextFromForeground)} ended.");
            }
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
    }
}
