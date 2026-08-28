namespace RezervEsnaf.Infrastructure.Payments.Iyzico;

public sealed class IyzicoSettings
{
    public const string SectionName = "Iyzico";

    public string ApiKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
}
