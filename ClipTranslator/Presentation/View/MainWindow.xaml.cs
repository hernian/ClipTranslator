using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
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
        private readonly TagLogger _logger = new(nameof(MainWindow));
        private MainViewModel? _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            this.DataContextChanged += MainWindow_DataContextChanged;
            this.Closing += MainWindow_Closing;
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
            this.Close();
            _logger.Debug($"{MainWindow_Closing} phase#2 ended.");
        }
    }
}