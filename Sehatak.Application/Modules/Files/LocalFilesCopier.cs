namespace Sehatak.Application.Modules.Files;

/// <summary>
/// Copies the files of this server's folders to the cloud storage, once, when a server starts to use it.
/// It skips what is already there and deletes nothing, so it can run again.
/// </summary>
public class LocalFilesCopier(LocalFileStore local, IFileStore cloud)
{
    public const string Command = "copy-files-to-cloud";

    public async Task<(int Copied, int Skipped)> CopyAsync()
    {
        var copied = 0;
        var skipped = 0;
        foreach (var key in local.GetAllKeys())
        {
            if (await cloud.ExistsAsync(key))
            {
                skipped++;
                continue;
            }

            await using var content = (await local.OpenAsync(key))!;
            await cloud.SaveAsync(key, content, FileKeys.GetContentType(key));
            copied++;
        }
        return (copied, skipped);
    }
}
