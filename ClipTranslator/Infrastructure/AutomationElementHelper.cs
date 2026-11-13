using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace ClipTranslator.Infrastructure
{
    public static class AutomationElementHelper
    {
        private static readonly TagLogger _logger = new(nameof(AutomationElementHelper));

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
