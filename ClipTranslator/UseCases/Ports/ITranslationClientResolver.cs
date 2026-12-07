namespace ClipTranslator.UseCases.Ports
{
    public interface ITranslationClientResolver
    {
        ITranslationClient Resolve();
    }
}
