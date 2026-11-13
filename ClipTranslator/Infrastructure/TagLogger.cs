using System.IO;
using Serilog;
using ClipTranslator.Model;

namespace ClipTranslator.Infrastructure
{
    public class TagLogger
    {
        public static void Initialize(IAppPathProvider pathProvider)
        {
            var logDir = pathProvider.GetPath(PathDefinitions.LOG);
            Directory.CreateDirectory(logDir);
            var logPath = Path.Combine(logDir, "log-.log");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    path: logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
                .WriteTo.Debug()
                .CreateLogger();
        }
        public static void CloseAndFlush()
        {
            Log.CloseAndFlush();
        }

        private readonly string _tag;

        public TagLogger(string tag)
        {
            _tag = $"[{tag}] ";
        }

        public void Debug(string msg)
        {
            Log.Debug(_tag + msg);
        }

        public void Debug(Exception ex, string msg)
        {
            Log.Debug(ex, _tag + msg);
        }

        public void Information(string msg)
        {
            Log.Information(_tag + msg);
        }

        public void Error(string msg)
        {
            Log.Error(msg);
        }

        public void Error(Exception ex, string msg)
        {
            Log.Error(ex, msg);
        }
    }
}
