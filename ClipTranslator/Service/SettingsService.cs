using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;

namespace ClipTranslator.Service
{
    public interface ISettingsService
    {
        AppSettings Current { get; }
        void Load();
        Task SaveAsync();
    }

    public class SettingsService : ISettingsService
    {
        public AppSettings Current {
            get {
                if (_appSettings is null)
                {
                    throw new InvalidOperationException("Cannot access 'Current' before loading is complete.");
                }
                return _appSettings;
            }
         }

        private readonly TagLogger _logger = new(nameof(SettingsService));

        private readonly IAppPathProvider _appPathProvider;

        private readonly Encoding _enc = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private AppSettings? _appSettings;

        public SettingsService(IAppPathProvider appPathProveder)
        {
            _logger.Debug("ctor.");
            _appPathProvider = appPathProveder;
        }

        public void Load()
        {
            _logger.Debug("Load started.");
            try
            {
                var filename = _appPathProvider.GetPath(PathDefinitions.SETTINGS_FILENAME);
                var json = File.ReadAllText(filename, _enc);
                _appSettings =  JsonSerializer.Deserialize<AppSettings>(json);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Failed to load settings. All settings are reset.");
                _appSettings = new AppSettings();
            }
            finally
            {
                _logger.Debug("Load ended.");
            }
        }

        public async Task SaveAsync()
        {
            _logger.Debug("Save started.");
            var filename = _appPathProvider.GetPath(PathDefinitions.SETTINGS_FILENAME);
            try
            {
                if (_appSettings is null)
                {
                    return;
                }
                await Task.Run(() =>
                {
                    Directory.CreateDirectory(_appPathProvider.AppPath);
                    var json = JsonSerializer.Serialize(_appSettings);
                    File.WriteAllText(filename, json, _enc);
                });
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Failed to write settings. filename: {filename}.");
            }
            finally
            {
                _logger.Debug("Save endend.");
            }
        }
    }
}
