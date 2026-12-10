using Microsoft.AspNetCore.Mvc;

namespace FlowDay.Agent.Controllers;

[ApiController]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    [HttpPost]
    public IActionResult Post() => Ok();
}
