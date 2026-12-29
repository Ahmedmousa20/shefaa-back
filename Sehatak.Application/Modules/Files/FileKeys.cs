namespace Sehatak.Application.Modules.Files;

public static class FileKeys
{
    public const string Public = "public/";
    public const string Private = "private/";

    /// <summary>A path from a request must not climb to another folder with "..".</summary>
    public static bool IsSafe(string key) =>
        !key.Contains('\\') && !key.Contains(':') && key.Split('/').All(part => part is not ("" or "." or ".."));

    public static string GetContentType(string key) => Path.GetExtension(key).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        _ => "image/jpeg"
    };
}
