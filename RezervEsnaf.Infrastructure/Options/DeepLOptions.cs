namespace RezervEsnaf.Infrastructure.Options;

public sealed class DeepLOptions
{
    public const string SectionName = "DeepL";

    public string ApiKey { get; init; } = string.Empty;
}
