using ClipTranslator.UseCases.Ports;
using ClipTranslator.Infrastructure;

namespace ClipTranslator.Platform.Windows
{
    public class TextCaptor : ITextCaptor
    {
        private readonly TagLogger _logger = new(nameof(TextCaptor));

        public TextCaptor()
        {
            _logger.Debug("ctor.");
        }

        public async Task<string?> CaptureTextAsync(CancellationToken ct)
        {
            _logger.Debug($"{nameof(CaptureTextAsync)} started.");
            try
            {
                var hWndForeground = WindowHelper.GetForeground();
                if (hWndForeground == IntPtr.Zero)
                {
                    return null;
                }
                var windowElement = await AutomationElementHelper.GetWindowElementAsync(hWndForeground, ct);
                var documentElement = await AutomationElementHelper.FindDocumentAsync(windowElement, ct);
                var text = await AutomationElementHelper.GetSelectedTextAsync(documentElement, ct);
                _logger.Debug($"Captured. text: {text ?? "(null)"}");
                return text;
            }
            finally
            {
                _logger.Debug($"{nameof(CaptureTextAsync)} ended.");
            }
        }
    }
}
