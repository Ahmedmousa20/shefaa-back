using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.WhatsApp;

namespace Sehatak.Api.Controllers.Public;

/// <summary>Meta calls this address by itself, so its signature takes the place of a login.</summary>
[ApiController]
[Route("api/webhooks/whatsapp")]
[AllowAnonymous]
public class WhatsAppWebhookController : ControllerBase
{
    // Meta's own limit for one report
    private const int MaxBytes = 3 * 1024 * 1024;

    private readonly IWhatsAppWebhookService _service;

    public WhatsAppWebhookController(IWhatsAppWebhookService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge) =>
        _service.IsVerification(mode, verifyToken) ? Content(challenge ?? string.Empty, "text/plain") : Forbidden();

    [HttpPost]
    [RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> Receive()
    {
        // The signature covers the exact bytes, so they are read before anything parses them
        using var body = new MemoryStream();
        await Request.Body.CopyToAsync(body);
        var bytes = body.ToArray();
        if (!_service.IsSigned(bytes, Request.Headers["X-Hub-Signature-256"])) return Forbidden();

        await _service.ReceiveAsync(bytes);
        return Ok();
    }

    private StatusCodeResult Forbidden() => StatusCode(StatusCodes.Status403Forbidden);
}
