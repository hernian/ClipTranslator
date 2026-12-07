using System;
using System.Collections.Generic;
using System.Text;
using ClipTranslator.Infrastructure;
using ClipTranslator.Model;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace ClipTranslator.Platform.Repository
{
    public interface IWindowPlacementRepository
    {
        WindowPlacement? Load();
        void Save(WindowPlacement? wp);
    }
    public class WindowPlacementRepository : IWindowPlacementRepository
    {
        private readonly TagLogger _logger = new(nameof(WindowPlacementRepository));
        private readonly IAppPathProvider _appPathProvider;
        private readonly Encoding _enc = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        public WindowPlacementRepository(IAppPathProvider appPathProvider)
        {
            _appPathProvider = appPathProvider;
        }

        public WindowPlacement? Load()
        {
            _logger.Debug($"{nameof(Load)} started.");
            var wp = default(WindowPlacement);
            try
            {
                var jsonPath = GetJsonPath();
                var json = File.ReadAllText(jsonPath, _enc);
                wp = JsonSerializer.Deserialize<WindowPlacement>(json);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to load WindowPlacement.");
            }
            finally
            {
                _logger.Debug($"{nameof(Load)} ended.");
            }
            return wp;
        }

        public void Save(WindowPlacement? wp)
        {
            _logger.Debug($"{nameof(Save)} started. wp: {wp}");
            try
            {
                if (wp is not null)
                {
                    var jsonPath = GetJsonPath();
                    var json = JsonSerializer.Serialize(wp);
                    File.WriteAllText(jsonPath, json);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write WindowPlacement.");
            }
            finally
            {
                _logger.Debug($"{nameof(Save)} ended.");
            }
        }

        private string GetJsonPath()
        {
            var jsonPath = Path.Combine(_appPathProvider.AppPath, PathDefinitions.WINDOWPLACEMENT_FILENAME);
            return jsonPath;
        }
    }
}
