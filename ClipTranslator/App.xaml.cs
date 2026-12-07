using System.Windows;
using System.Windows.Interop;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;
using ClipTranslator.Platform.Browser;
using ClipTranslator.Platform.Repository;
using ClipTranslator.Platform.Site;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Presentation.View;
using ClipTranslator.Presentation.ViewModel;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;
using ClipTranslator.UseCases.UseCases;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Extensions.DependencyInjection;


namespace ClipTranslator
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static IServiceProvider ConfigureServiceProvider()
        {
            var services = new ServiceCollection();
            services.AddSingleton<IAppPathProvider, AppPathProvider>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<AppSettings>(sp =>
            {
                var ss = sp.GetRequiredService<ISettingsService>();
                return ss.Current;
            });
            services.AddSingleton<IClipboardService, ClipboardService>();
            services.AddSingleton<IWindowPlacementRepository, WindowPlacementRepository>();
            services.AddSingleton<IWindowTrackerService, WindowTrackerService>();
            services.AddSingleton<HotkeyService>();
            services.AddSingleton<IHotkeyService>(sp => sp.GetRequiredService<HotkeyService>());
            services.AddSingleton<IHotkeyViewService>(sp => sp.GetRequiredService<HotkeyService>());
            services.AddSingleton<ITextCaptor, TextCaptor>();
            services.AddSingleton<IBrowserResolver, BrowserResolver>();
            services.AddSingleton<ITranslationClientResolver, TranslationClientResolver>();
            services.AddSingleton<ITranslateTextUseCase, TranslateTextUseCase>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainWindow>();
            return services.BuildServiceProvider();
        }

        private TagLogger _logger = new(nameof(App));

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            var serviceProvider = ConfigureServiceProvider();
            var appPathProvider = serviceProvider.GetRequiredService<IAppPathProvider>();
            TagLogger.Initialize(appPathProvider);
            _logger.Information("ClipTranlator started.");
            _logger.Debug($"{nameof(Application_Startup)} started");

            // 誰かがAppSettingsを必要とする前に設定をロードしておく
            var settingsService = serviceProvider.GetRequiredService<ISettingsService>();
            settingsService.Load();

            // ViewModelとWindowの初期化
            var viewModel = serviceProvider.GetRequiredService<MainViewModel>();
            var mainWindow = serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = viewModel;
            var helper = new WindowInteropHelper(mainWindow);
            helper.EnsureHandle();

            var trayIcon = (TaskbarIcon)FindResource("TrayIcon");
            trayIcon.DataContext = viewModel;

            _logger.Debug($"{nameof(Application_Startup)} ends");
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            (TryFindResource("TrayIcon") as TaskbarIcon)?.Dispose();
            _logger.Information("ClopTranslator ended.");
            TagLogger.CloseAndFlush();
        }
    }

}
