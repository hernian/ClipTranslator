using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ClipTranslator.Infrastructure;
using ClipTranslator.Presentation.ViewModel;

namespace ClipTranslator.Presentation.View
{
    /// <summary>
    /// SettingsDialogBox.xaml の相互作用ロジック
    /// </summary>
    public partial class SettingsDialogBox : Window
    {
        private readonly TagLogger _logger = new(nameof(SettingsDialogBox));
        private readonly SettingsViewModel _viewModel;
        public SettingsDialogBox(SettingsViewModel viewModel)
        {
            _logger.Debug("ctor started.");
            InitializeComponent();
            this.DataContext = viewModel;
            _viewModel = viewModel;
            _viewModel.Accepted += ViewModel_Accepted;
            _logger.Debug("ctor ended.");
        }

        private void ViewModel_Accepted(object? sender, AcceptedEventArgs e)
        {
            _logger.Debug($"{nameof(ViewModel_Accepted)} started.");
            this.DialogResult = e.Accepted;
            _logger.Debug($"{nameof(ViewModel_Accepted)} ended.");
        }
    }
}
