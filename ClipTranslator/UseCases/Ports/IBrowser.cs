using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Automation;

namespace ClipTranslator.UseCases.Ports
{
    public interface IBrowser
    {
        IntPtr HWindow { get; }
        AutomationElement WindowElement { get; }
        Task EnsureBrowserOpenAsync(CancellationToken ct);
        Task<AutomationElement> NavigateToAsync(string url, CancellationToken ct);
    }
}
