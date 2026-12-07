namespace ClipTranslator.UseCases.Ports
{
    public interface ITextCaptor
    {
        Task<string?> CaptureTextAsync(CancellationToken ct);
    }
}
