using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace ClipTranslator.Infrastructure
{
    public interface IClipboardService
    {
        string GetText();
        void SetText(string text);
    }
    public class ClipboardService : IClipboardService
    {
        public string GetText()
        {
            if (!Clipboard.ContainsText())
            {
                return string.Empty;
            }
            return Clipboard.GetText();
        }
        public void SetText(string text)
        {
            Clipboard.SetText(text);
        }
    }
}
