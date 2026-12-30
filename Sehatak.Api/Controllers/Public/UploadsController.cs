using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Files;

namespace Sehatak.Api.Controllers.Public;

/// <summary>The pictures of the public pages. It reads only public files, never receipts or medical files.</summary>
[ApiController]
[AllowAnonymous]
[Route("uploads")]
public class UploadsController(IFileStorageService fileStorage) : ControllerBase
{
    [HttpGet("{**path}")]
    public async Task<IActionResult> Get(string path)
    {
        var file = await fileStorage.OpenPublicAsync(path);
        if (file == null) return NotFound();

        // A new picture gets a new name, so the browser can keep this one
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, file.ContentType);
    }
}
