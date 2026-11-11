using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ClipTranslator.Infrastructure;
using ClipTranslator.Presentation.ViewModel;

namespace ClipTranslator.Presentation.View
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int HOTKEYID_TOJAPANESE = 1;
        private const int HOTKEYID_TOENGLISH = 2;
        private readonly TagLogger _logger = new(nameof(MainWindow));

        private readonly IHotkeyViewService _hotkeyViewService;

        private Hotkey _hotkeyToJapanese = new Hotkey(Alt: true, Control: true, Shift: false, Win: false, Key: Key.J);
        private Hotkey _hotkeyToEnglish = new Hotkey(Alt: true, Control: true, Shift: false, Win: false, Key: Key.E);
        private MainViewModel? _viewModel;

        public MainWindow(IHotkeyViewService hotKeyViewService)
        {
            InitializeComponent();
            _hotkeyViewService = hotKeyViewService;
            _hotkeyViewService.HotKeyPressed += HotkeyViewService_HotKeyPressed;
            this.DataContextChanged += MainWindow_DataContextChanged;
            this.Closing += MainWindow_Closing;
        }

        private async void HotkeyViewService_HotKeyPressed(object? sender, HotKeyEventArgs e)
        {
            _logger.Debug($"{nameof(HotkeyViewService_HotKeyPressed)}. Id: {e.Id}");
            if (_viewModel is null)
            {
                throw new InvalidOperationException($"{nameof(HotkeyViewService_HotKeyPressed)} invoked but ViewModel is null.");
            }
            switch (e.Id)
            {
                case HOTKEYID_TOJAPANESE:
                    await _viewModel.TranslateCommand.ExecuteAsync("日本語");
                    break;
                case HOTKEYID_TOENGLISH:
                    await _viewModel.TranslateCommand.ExecuteAsync("英語");
                    break;
                default:
                    break;
            }
        }

        public void InitializeHotkey()
        {
            var helper = new WindowInteropHelper(this);
            var hwndSource = HwndSource.FromHwnd(helper.Handle);
            hwndSource.AddHook(WndProc);

            // Windowハンドルが生成されるまでHotkeyの初期化はできないので、コンストラクタでは初期化できない
            // InitializeHotkeyはShowの後に呼び出されるためWindowハンドルは生成済み
            _hotkeyViewService.SetWindow(this);
            _hotkeyViewService.RegisterHotKey(HOTKEYID_TOJAPANESE, _hotkeyToJapanese);
            _hotkeyViewService.RegisterHotKey(HOTKEYID_TOENGLISH, _hotkeyToEnglish);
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
            _hotkeyViewService.UnregisterHotKey(HOTKEYID_TOENGLISH);
            _hotkeyViewService.UnregisterHotKey(HOTKEYID_TOJAPANESE);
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