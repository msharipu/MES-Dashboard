namespace MES.SyncApi.Options;

public sealed class ApiKeyAuthOptions
{
    public const string SectionName = "ApiAuth";

    public string HeaderName { get; set; } = "X-Api-Key";
    public string ApiKey { get; set; } = "change-this-key";
}
