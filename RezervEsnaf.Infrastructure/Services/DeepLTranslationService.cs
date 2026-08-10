using DeepL;
using Microsoft.Extensions.Options;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Infrastructure.Options;

namespace RezervEsnaf.Infrastructure.Services;

public sealed class DeepLTranslationService : ITranslationService
{
    private readonly DeepLOptions _options;

    public DeepLTranslationService(IOptions<DeepLOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    public async Task<IReadOnlyList<string>> TranslateAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(texts);

        if (texts.Count == 0)
        {
            return Array.Empty<string>();
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sourceLanguage);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetLanguage);

        var translatedTexts = texts.ToArray();
        var nonEmptyTexts = texts
            .Select((text, index) => new { Text = text, Index = index })
            .Where(item => !string.IsNullOrWhiteSpace(item.Text))
            .ToArray();

        if (nonEmptyTexts.Length == 0)
        {
            return translatedTexts;
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "DeepL API key is not configured.");
        }

        var client = new DeepLClient(_options.ApiKey);
        var results = await client.TranslateTextAsync(
            nonEmptyTexts.Select(item => item.Text),
            sourceLanguage,
            targetLanguage,
            cancellationToken: cancellationToken);

        for (var index = 0; index < nonEmptyTexts.Length; index++)
        {
            translatedTexts[nonEmptyTexts[index].Index] = results[index].Text;
        }

        return translatedTexts;
    }
}
