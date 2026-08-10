namespace RezervEsnaf.Application.Interfaces.Services;

public interface ITranslationService
{
    Task<IReadOnlyList<string>> TranslateAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken);
}
