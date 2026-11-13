using System.IO;
using ClipTranslator.Model;

namespace ClipTranslator.Infrastructure
{
    public interface IAppPathProvider
    {
        string AppPath { get; }
        string GetPath(string subDir);
    }

    public class AppPathProvider : IAppPathProvider
    {
        public string AppPath { get; init; }
        public AppPathProvider()
        {
            var appLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            this.AppPath = Path.Combine(appLocal, PathDefinitions.FACTORY, PathDefinitions.APPLICATION);
        }
        public string GetPath(string subDir)
        {
            return Path.Combine(this.AppPath, subDir);
        }
    }
}
