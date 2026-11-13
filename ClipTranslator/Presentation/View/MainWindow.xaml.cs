using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ClipTranslator.Infrastructure;
using ClipTranslator.Presentation.ViewModel;
using ClipTranslator.Service;

namespace ClipTranslator.Presentation.View
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int HOTKEYID_TOJAPANESE = 1;
        private const int HOTKEYID_TOENGLISH = 2;
        private static readonly ImmutableDictionary<int, string> ID_TO_LANG = new Dictionary<int, string>()
        {
            { HOTKEYID_TOJAPANESE, "日本語" },
            { HOTKEYID_TOENGLISH, "英語" }
        }.ToImmutableDictionary();

        private readonly TagLogger _logger = new(nameof(MainWindow));
        private readonly ISettingsService _settingsService;
        private readonly IHotkeyViewService _hotkeyViewService;
        private readonly IClipboardService _clipboardService;

        private MainViewModel? _viewModel;

        public MainWindow(ISettingsService settingsService, IHotkeyViewService hotKeyViewService, IClipboardService clipboardService)
        {
            InitializeComponent();
            _settingsService = settingsService;
            _hotkeyViewService = hotKeyViewService;
            _hotkeyViewService.HotKeyPressed += HotkeyViewService_HotKeyPressed;
            _clipboardService = clipboardService;
            this.SourceInitialized += MainWindow_SourceInitialized;
            this.DataContextChanged += MainWindow_DataContextChanged;
            this.Closing += MainWindow_Closing;
        }

        private void MainWindow_SourceInitialized(object? sender, EventArgs e)
        {
            _logger.Debug("MainWindow_SourceInitialized started.");

            var helper = new WindowInteropHelper(this);
            var hwndSource = HwndSource.FromHwnd(helper.Handle);
            hwndSource.AddHook(WndProc);

            _clipboardService.Initialize(helper.Handle);

            // Windowハンドルが生成されるまでHotkeyの初期化はできないので、コンストラクタでは初期化できない
            // InitializeHotkeyはShowの後に呼び出されるためWindowハンドルは生成済み
            _hotkeyViewService.SetWindow(this);
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.HotkeyToJapanese);
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOENGLISH, _settingsService.Current.HotkeyToEnglish);
            _logger.Debug("MainWindow_SourceInitialized ended.");

            // これ以降、設定が変更されたらイベント通知で受け取り動作へ反映する
            _settingsService.Current.PropertyChanged += AppSettings_PropertyChanged;

            _logger.Debug("MainWindow_SourceInitialized ended.");
        }

        private void AppSettings_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            _logger.Debug($"{nameof(AppSettings_PropertyChanged)} started. PropertyName: {e.PropertyName}");
            if (e.PropertyName == nameof(AppSettings.HotkeyToJapanese))
            {
                _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.HotkeyToJapanese);
            }
            else if (e.PropertyName == nameof(AppSettings.DefaultHotkeyToEnglish))
            {
                _hotkeyViewService.RegisterHotkey(HOTKEYID_TOENGLISH, _settingsService.Current.HotkeyToEnglish);
            }
            _logger.Debug($"{nameof(AppSettings_PropertyChanged)} ended. PropertyName: {e.PropertyName}");
        }

        private async void HotkeyViewService_HotKeyPressed(object? sender, HotKeyEventArgs e)
        {
            var id = e.Id;
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} phase#1 started. Id: {id}");
            if (_viewModel is null)
            {
                throw new InvalidOperationException($"{nameof(HotkeyViewService_HotKeyPressed)} invoked but ViewModel is not set.");
            }
            // ここで一度呼び出し元へ返る
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} phase#1 ended. Id: {id}");
            await Task.Yield();
            // イベントハンドラの呼び出しツリーから抜けた状態で重い処理を行う。
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} phase#2 started. Id: {id}");
            var textToTranslate = await Task.Run(AutomationElementHelper.FindSelectedTextInForegroundWindow);
            if (!string.IsNullOrWhiteSpace(textToTranslate))
            {
                _viewModel.Text = textToTranslate;
                var lang = ID_TO_LANG[e.Id];
                await _viewModel.TranslateCommand.ExecuteAsync(lang);
            }
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} phase#2 ended. Id: {id}");
        }

        private async Task<string?> GetSelectedTextFromForgroundAsync()
        {
            _logger.Debug($"{nameof(GetSelectedTextFromForgroundAsync)} started.");
            try
            {
                var guidStr = Guid.NewGuid().ToString("N");
                _logger.Debug($"Clipboard marker: {guidStr}");
                _clipboardService.SetText(guidStr);
                SendInputHelper.SendControl(Key.C);
                var stopwatch = Stopwatch.StartNew();
                var timeout = TimeSpan.FromSeconds(1);
                while (stopwatch.Elapsed < timeout)
                {
                    var r = await _clipboardService.WaitClipboardChangedAsync(TimeSpan.FromSeconds(1));
                    if (r)
                    {
                        var text = _clipboardService.GetText();
                        _logger.Debug($"Clipboard Text: {text}");
                        if (text != guidStr)
                        {
                            _logger.Debug($"Get selected text: {text}");
                            return text;
                        }
                    }
                }
            }
            finally
            {
                _logger.Debug($"{nameof(GetSelectedTextFromForgroundAsync)} ended.");
            }
            return null;
        }

        private void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            _logger.Debug($"{nameof(MainWindow_DataContextChanged)}. NewValue: {e.NewValue is MainViewModel}");
            _viewModel = e.NewValue as MainViewModel;
        }

        private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _logger.Debug($"{MainWindow_Closing} phase#1 started.");
            this.IsEnabled = false;
            e.Cancel = true;
            this.Closing -= MainWindow_Closing;
            _logger.Debug($"{MainWindow_Closing} phase#1 ended.");
            // ここで一度呼び出し元へ戻る
            await Task.Yield();

            _logger.Debug($"{MainWindow_Closing} phase#2 started.");
            if (_viewModel is not null)
            {
                await _viewModel.CloseAsync();
                await _viewModel.DisposeAsync();
            }
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOENGLISH);
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOJAPANESE);
            this.Close();
            _logger.Debug($"{MainWindow_Closing} phase#2 ended.");
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            handled = _hotkeyViewService.ProcessWindowMessage(msg, wParam);
            return IntPtr.Zero;
        }
    }
}