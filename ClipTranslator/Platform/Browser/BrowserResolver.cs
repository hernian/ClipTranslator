using System;
using System.Collections.Generic;
using System.Text;
using ClipTranslator.Infrastructure;
using ClipTranslator.Platform.Browser.Chrome;
using ClipTranslator.Platform.Windows;
using ClipTranslator.Service;
using ClipTranslator.UseCases.Ports;

namespace ClipTranslator.Platform.Browser
{
    public class BrowserResolver : IBrowserResolver
    {
        private readonly TagLogger _logger = new(nameof(BrowserResolver));
        private readonly ISettingsService _settingsService;
        private readonly IWindowTrackerService _windowTrackerService;

        public BrowserResolver(
            ISettingsService settingsService,
            IWindowTrackerService windowTrackerService)
        {
            _logger.Debug("ctor.");
            _settingsService = settingsService;
            _windowTrackerService = windowTrackerService;
        }

        public IBrowser Resolve()
        {
            _logger.Debug($"{nameof(Resolve)} started.");
            try
            {
                var tag = _settingsService.Current.Browser;
                var browser = tag switch
                {
                    ChromeBrowser.TAG => new ChromeBrowser(_settingsService, _windowTrackerService),
                    _ => throw new InvalidOperationException($"Unknown browser selected. Browser: {tag}")
                };
                return browser;
            }
            finally
            {
                _logger.Debug($"{nameof(Resolve)} ended.");
            }
        }
    }
}
