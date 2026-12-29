using Sehatak.Application.Modules.Files;

namespace Sehatak.Tests;

public class FileKeysTests
{
    [Theory]
    [InlineData("private/receipts/5/a.png", true)]
    [InlineData("public/doctors/5/a.jpg", true)]
    [InlineData("public/../private/receipts/5/a.png", false)]
    [InlineData("private/medical/5/../6/a.png", false)]
    [InlineData("public/..\\private\\a.png", false)]
    [InlineData("public//etc/passwd", false)]
    [InlineData("public/", false)]
    public void Only_a_key_inside_its_folder_is_safe(string key, bool isSafe) =>
        Assert.Equal(isSafe, FileKeys.IsSafe(key));

    [Fact]
    public void The_storage_settings_are_complete_or_empty()
    {
        Assert.True(new CloudStorageOptions().IsEmpty);

        var options = new CloudStorageOptions { Endpoint = "https://storage.example", Bucket = "files" };
        Assert.False(options.IsEmpty);
        Assert.False(options.IsComplete);
    }
}
