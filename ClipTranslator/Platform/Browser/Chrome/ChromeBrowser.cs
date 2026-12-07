using System.Diagnostics;
using System.DirectoryServices;
using System.Text;
using System.Windows.Automation;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;
using Microsoft.Win32;
using System.Windows;

namespace ClipTranslator.Platform.Browser.Chrome
{
    public class ChromeBrowser : IBrowser
    {
        public const string TAG = "Chrome";
        private const string CHROME_EXE = "chrome.exe";
        private static readonly TagLogger _logger = new(nameof(ChromeBrowser));

        private static async Task<(IntPtr, AutomationElement, AutomationElement)> StartBrowserAsync(WindowPlacement? wp, CancellationToken ct)
        {
            _logger.Debug($"{nameof(StartBrowserAsync)} started.");
            try
            {
                var title = Guid.NewGuid().ToString("N");
                var argSb = new StringBuilder();
                argSb.Append("--new-window");
                if (wp is not null)
                {
                    if (wp.State == WindowPlacementState.Normal)
                    {
                        argSb.Append($" --window-position={wp.NormalPosition.Left},{wp.NormalPosition.Top}");
                        var w = wp.NormalPosition.Right - wp.NormalPosition.Left;
                        var h = wp.NormalPosition.Bottom - wp.NormalPosition.Top;
                        argSb.Append($" --window-size={w},{h}");
                    }
                }
                argSb.Append($" \"data:text/html,<title>{title}</title>\"");
                var style = (wp?.State ?? WindowPlacementState.Normal) switch
                {
                    WindowPlacementState.Minimized => ProcessWindowStyle.Minimized,
                    WindowPlacementState.Maximized => ProcessWindowStyle.Maximized,
                    WindowPlacementState.Normal => ProcessWindowStyle.Normal,
                    _ => throw new InvalidOperationException($"Unknown WindowState. WindowState: {wp?.State}")
                };

                var psi = new ProcessStartInfo
                {
                    FileName = CHROME_EXE,
                    Arguments = argSb.ToString(),
                    UseShellExecute = true,
                    WindowStyle = style
                };
                using var process = Process.Start(psi);
                var hWndChrome = await FindindowAsync(title, ct);
                var windowElement = await AutomationElementHelper.GetWindowElementAsync(hWndChrome, ct);
                var documentElement = await FindDocumentAsync(title, windowElement, ct);
                return (hWndChrome, windowElement, documentElement);
            }
            finally
            {
                _logger.Debug($"{nameof(StartBrowserAsync)} ended.");
            }
        }

        private static async Task<IntPtr> FindindowAsync(string title, CancellationToken ct)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var hWndChrome = WindowHelper.FindWindowByTitleContains(title);
                if (hWndChrome != IntPtr.Zero)
                {
                    return hWndChrome;
                }
                await Task.Delay(100, ct);
            }
        }

        private static async Task<AutomationElement> FindDocumentAsync(string title, AutomationElement windowElement, CancellationToken ct)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var documentElement = await AutomationElementHelper.FindDocumentAsync(windowElement, ct);
                if (documentElement.Current.Name == title)
                {
                    return documentElement;
                }
            }
        }

        public IntPtr HWindow
        {
            get
            {
                if (_hWndChrome == IntPtr.Zero)
                {
                    throw new InvalidOperationException("_hWndChrome is null.");
                }
                return _hWndChrome;
            }
        }

        public AutomationElement WindowElement
        {
            get
            {
                if (_windowElement is null)
                {
                    throw new InvalidOperationException("_windowElement is null.");
                }
                return _windowElement;
            }
        }

        private readonly ISettingsService _settingsService;
        private readonly IWindowTrackerService _windowTrackerService;
        private IntPtr _hWndChrome;
        private AutomationElement? _windowElement;
        private AutomationElement? _documentElement;

        public ChromeBrowser(
            ISettingsService settingsService,
            IWindowTrackerService windowTrackerService)
        {
            _logger.Debug("ctor started.");
            _settingsService = settingsService;
            _windowTrackerService = windowTrackerService;
            _logger.Debug("ctor ended.");
        }

        public async Task EnsureBrowserOpenAsync(CancellationToken ct)
        {
            _logger.Debug($"{nameof(EnsureBrowserOpenAsync)} started.");
            ct.ThrowIfCancellationRequested();
            var trackerInfo = await _windowTrackerService.GetInfoAsync(ct);
            _logger.Debug($"trackerInfo. Tag: {trackerInfo.Tag}, HWndTarget: 0x{(nuint)trackerInfo.HWndTarget:X}, WindowPlacement: {trackerInfo.WindowPlacement}");
            if (trackerInfo.Tag == TAG && trackerInfo.HWndTarget != IntPtr.Zero)
            {
                _logger.Debug("Reuse exsting chrome.");
                _hWndChrome = trackerInfo.HWndTarget;
                _windowElement = await AutomationElementHelper.GetWindowElementAsync(_hWndChrome, ct);
                _documentElement = await AutomationElementHelper.FindDocumentAsync(_windowElement, ct);
            }
            else
            {
                _logger.Debug("Starting new chrome.");
                (_hWndChrome, _windowElement, _documentElement) = await StartBrowserAsync(trackerInfo.WindowPlacement, ct);
                if (trackerInfo.WindowPlacement is not null)
                {
                    await Task.Delay(100, ct);
                    _logger.Debug($"Restore window placement. windowPlacement: {trackerInfo.WindowPlacement}");
                    WindowHelper.SetWindowPlacement(_hWndChrome, trackerInfo.WindowPlacement);
                    await Task.Delay(100, ct);
                }
                await _windowTrackerService.SetWindowAsync(TAG, _hWndChrome, ct);
            }
        }

        public async Task<AutomationElement> NavigateToAsync(string url, CancellationToken ct)
        {
            _logger.Debug($"{nameof(NavigateToAsync)} started.");
            if (_windowElement is null || _documentElement is null)
            {
                throw new InvalidOperationException($"WindowElement is null.");
            }
            try
            {
                var currentDocumentRuntimeId = _documentElement.GetRuntimeId();
                await WindowHelper.SetForegroundAsync(_hWndChrome, ct);
                var addrBar = FindAddressBar();
                await AutomationElementHelper.SetFocusAsync(addrBar, ct);
                AutomationElementHelper.SetText(addrBar, url);
                await Task.Delay(10, ct);
                SendInputHelper.SendReturn();
                await Task.Delay(100, ct);
                while (true)
                {
                    var newDocumentElement = await AutomationElementHelper.FindDocumentAsync(_windowElement, ct);
                    var newDocumentRuntimeId = newDocumentElement.GetRuntimeId();
                    if (!currentDocumentRuntimeId.SequenceEqual(newDocumentRuntimeId))
                    {
                        _documentElement = newDocumentElement;
                        return _documentElement;
                    }
                    await Task.Delay(100, ct);
                }
            }
            finally
            {
                _logger.Debug($"{nameof(NavigateToAsync)} started.");
            }
        }

        private AutomationElement FindAddressBar()
        {
            _logger.Debug($"{nameof(FindAddressBar)} started.");
            if (_windowElement is null)
            {
                throw new InvalidOperationException("No WindowElement.");
            }
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.ClassNameProperty, "OmniboxViewViews"),
                new PropertyCondition(AutomationElement.NameProperty, "アドレス検索バー"));
            var addrBar = _windowElement.FindFirst(TreeScope.Descendants, condition)
                ?? throw new InvalidOperationException("Filed to find AddressBar of Chrome.");
            var controlType = addrBar.Current.ControlType;
            var name = addrBar.Current.Name;
            var valuePattern = (ValuePattern)addrBar.GetCurrentPattern(ValuePattern.Pattern);
            _logger.Debug($"  ControlType: {controlType.ProgrammaticName}, Name: {name}, ValuePattern: {valuePattern is not null}");
            _logger.Debug($"{nameof(FindAddressBar)} ended.");
            return addrBar;
        }
    }
}
