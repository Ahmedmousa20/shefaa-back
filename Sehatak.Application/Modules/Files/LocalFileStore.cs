namespace Sehatak.Application.Modules.Files;

/// <summary>The folders of a computer without cloud storage, such as a developer's.</summary>
public record LocalFolders(string PublicRoot, string PrivateRoot);

public class LocalFileStore(LocalFolders folders) : IFileStore
{
    public async Task SaveAsync(string key, Stream content, string contentType)
    {
        var path = GetPath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew);
        await content.CopyToAsync(file);
    }

    public Task<Stream?> OpenAsync(string key)
    {
        var path = GetPath(key);
        return Task.FromResult<Stream?>(File.Exists(path) ? File.OpenRead(path) : null);
    }

    public Task<bool> ExistsAsync(string key) => Task.FromResult(File.Exists(GetPath(key)));

    public Task DeleteAsync(string key)
    {
        var path = GetPath(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    /// <summary>The keys of all the files in the two folders, to copy them to the cloud.</summary>
    public IEnumerable<string> GetAllKeys() =>
        GetKeys(folders.PublicRoot, FileKeys.Public).Concat(GetKeys(folders.PrivateRoot, FileKeys.Private));

    private static IEnumerable<string> GetKeys(string root, string prefix) =>
        Directory.Exists(root)
            ? Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                .Select(path => prefix + Path.GetRelativePath(root, path).Replace('\\', '/'))
            : [];

    private string GetPath(string key) => key.StartsWith(FileKeys.Public, StringComparison.Ordinal)
        ? Path.Combine(folders.PublicRoot, key[FileKeys.Public.Length..])
        : Path.Combine(folders.PrivateRoot, key[FileKeys.Private.Length..]);
}
