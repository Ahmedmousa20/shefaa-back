namespace Sehatak.Application.Modules.Files;

/// <summary>
/// The CloudStorage section of appsettings. Made for Cloudflare R2, and works with any storage that speaks the S3 API.
/// While all of it is empty the files stay in the folders of this server.
/// </summary>
public class CloudStorageOptions
{
    /// <summary>For R2: https://ACCOUNT_ID.r2.cloudflarestorage.com, without the name of the bucket.</summary>
    public string Endpoint { get; set; } = "";
    public string Bucket { get; set; } = "";
    public string AccessKeyId { get; set; } = "";
    public string SecretAccessKey { get; set; } = "";

    private string[] Values => [Endpoint, Bucket, AccessKeyId, SecretAccessKey];

    public bool IsEmpty => Values.All(string.IsNullOrWhiteSpace);
    public bool IsComplete => !Values.Any(string.IsNullOrWhiteSpace);
}
