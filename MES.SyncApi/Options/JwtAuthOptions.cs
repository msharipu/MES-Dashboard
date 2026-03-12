namespace MES.SyncApi.Options;

public sealed class JwtAuthOptions
{
    public const string SectionName = "JwtAuth";

    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public bool RequireHttpsMetadata { get; set; } = true;
    public string RequiredScope { get; set; } = "mes.sync";
}
