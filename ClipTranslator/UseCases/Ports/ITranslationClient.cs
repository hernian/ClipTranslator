namespace ClipTranslator.UseCases.Ports
{
    public interface ITranslationClient
    {
        Task TranslateTextAsync(IBrowser browser, string text, string lang, CancellationToken ct);
    }
}
