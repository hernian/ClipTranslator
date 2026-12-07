using System.Windows;
using System.Windows.Interop;
using ClipTranslator.Infrastructure;
using ClipTranslator.Platform.Windows;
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
        private const string TRANSLATE_TO = "日本語";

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
            _hotkeyViewService.UnregisterHotkey(HOTKEYID_TOJAPANESE);
            var settingsDialog = new SettingsDialogBox(e.ViewModel);
            settingsDialog.Owner = this;
            e.Result = settingsDialog.ShowDialog();
            // ホットキーは一旦解除たので、OK/キャンセルに関わらず再設定する
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.Hotkey);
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
            _hotkeyViewService.RegisterHotkey(HOTKEYID_TOJAPANESE, _settingsService.Current.Hotkey);

            _logger.Debug($"{nameof(MainWindow_SourceInitialized)} ended.");
        }

        private async void HotkeyViewService_HotKeyPressed(object? sender, HotKeyEventArgs e)
        {
            var id = e.Id;
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} started. Id: {id}");
            if (_viewModel is null)
            {
                throw new InvalidOperationException($"{nameof(HotkeyViewService_HotKeyPressed)} invoked but ViewModel is not set.");
            }
            try
            {
                var canExecute = _viewModel.TranslateCommand.CanExecute(null);
                _logger.Debug($"canExecute: {canExecute}");
                if (canExecute)
                {
                    await _viewModel.TranslateCommand.ExecuteAsync(null);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, nameof(HotkeyViewService_HotKeyPressed));
            }
            finally
            {
                _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)} ended. Id: {id}");
            }
        }

        private void ViewModel_CloseRequired(object? sender, EventArgs e)
        {
            _logger.Debug($"{nameof(ViewModel_CloseRequired)} started. _closing: {_closing}");
            this.IsEnabled = false;
            this.Hide();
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