using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ClipTranslator.Infrastructure;
using ClipTranslator.Presentation.ViewModel;
using ClipTranslator.Service;
using ClipTranslator.Model;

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
        private readonly MainViewModel _viewModel;
        private readonly ISettingsService _settingsService;
        private readonly IHotkeyViewService _hotkeyViewService;
        private readonly IClipboardService _clipboardService;
        private bool _closing;


        public MainWindow(
            MainViewModel viewModel,
            ISettingsService settingsService,
            IHotkeyViewService hotKeyViewService,
            IClipboardService clipboardService)
        {
            _logger.Debug("ctor started.");
            InitializeComponent();
            this.DataContext = viewModel;
            _viewModel = viewModel;
            _viewModel.ConfigureSettingsRequried += ViewModel_ConfigureSettingsRequried;
            _viewModel.CloseRequired += ViewModel_CloseRequired;
            _settingsService = settingsService;
            _hotkeyViewService = hotKeyViewService;
            _hotkeyViewService.HotKeyPressed += HotkeyViewService_HotKeyPressed;
            _clipboardService = clipboardService;
            this.SourceInitialized += MainWindow_SourceInitialized;
            this.Closing += MainWindow_Closing;
            _logger.Debug("ctor ended.");
        }

        private void ViewModel_ConfigureSettingsRequried(object? sender, ConfigureSettingsRequiredEventArgs e)
        {
            _logger.Debug($"{nameof(ViewModel_ConfigureSettingsRequried)} started.");
            // ホットキーの設定中に反応しないように一旦解除しておく
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOENGLISH);
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOJAPANESE);
            var settingsDialog = new SettingsDialogBox(e.ViewModel);
            settingsDialog.Owner = this;
            e.Result = settingsDialog.ShowDialog();
            // ホットキーは一旦解除たので、OK/キャンセルに関わらず再設定する
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.HotkeyToJapanese);
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOENGLISH, _settingsService.Current.HotkeyToEnglish);
            _logger.Debug($"{nameof(ViewModel_ConfigureSettingsRequried)} ended.");
        }

        private void MainWindow_SourceInitialized(object? sender, EventArgs e)
        {
            _logger.Debug($"{nameof(MainWindow_SourceInitialized)} started.");

            var helper = new WindowInteropHelper(this);
            var hwndSource = HwndSource.FromHwnd(helper.Handle);
            hwndSource.AddHook(WndProc);

            _clipboardService.Initialize(helper.Handle);

            // Windowハンドルが生成されるまでHotkeyの初期化はできないので、コンストラクタでは初期化できない
            // InitializeHotkeyはShowの後に呼び出されるためWindowハンドルは生成済み
            _hotkeyViewService.SetWindow(helper.Handle);
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.HotkeyToJapanese);
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOENGLISH, _settingsService.Current.HotkeyToEnglish);

            _logger.Debug($"{nameof(MainWindow_SourceInitialized)} ended.");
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

            // TODO:ここでCanExecuteで確認しても awaitが入るのでその間に状態が変わる可能性がある！！
            // MainViewModelのCommandを呼び出してコマンド実行中状態にしてから、翻訳対象のテキストを取得した方が良い
            var canExecute = _viewModel.TranslateCommand.CanExecute(null);
            _logger.Debug($"canExecute: {canExecute}");
            if (canExecute)
            {
                var textToTranslate = await Task.Run(AutomationElementHelper.FindSelectedTextInForegroundWindow);
                if (!string.IsNullOrWhiteSpace(textToTranslate))
                {
                    _viewModel.Text = textToTranslate;
                    var lang = ID_TO_LANG[id];
                    await _viewModel.TranslateCommand.ExecuteAsync(lang);
                }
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

        private void ViewModel_CloseRequired(object? sender, EventArgs e)
        {
            _logger.Debug($"{nameof(ViewModel_CloseRequired)} started. _closing: {_closing}");
            this.IsEnabled = false;
            this.Hide();
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOENGLISH);
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOJAPANESE);
            Dispatcher.BeginInvoke(CloseSelf);
            _logger.Debug($"{nameof(ViewModel_CloseRequired)} ended.");
        }

        private void CloseSelf()
        {
            _logger.Debug($"{nameof(CloseSelf)} started.");
            // _closingをtrueにしないとMainWindow_Closingでキャンセルされる
            _closing = true;
            this.Close();
            _logger.Debug($"{nameof(CloseSelf)} ended.");
        }

        private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _logger.Debug($"{nameof(MainWindow_Closing)} started. _closing: {_closing}");
            try
            {
                if (_closing)
                {
                    return;
                }
                this.IsEnabled = false;
                this.Hide();
                e.Cancel = true;
                if (_viewModel.CloseCommand.CanExecute(null))
                {
                    await _viewModel.CloseCommand.ExecuteAsync(null);
                }
            }
            finally
            {
                _logger.Debug($"{nameof(MainWindow_Closing)} ended.");
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            handled = _hotkeyViewService.ProcessWindowMessage(msg, wParam);
            if (!handled)
            {
                handled = _clipboardService.ProcessWindowMessage(msg);
            }
            return IntPtr.Zero;
        }
    }
}