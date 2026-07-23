using Microsoft.AspNetCore.Mvc;
using Talk2DB.Models;
using Talk2DB.Services;

namespace Talk2DB.Controllers
{
    [Route("chat")]
    public class ChatController : Controller
    {
        private readonly IChatAgentService _agent;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IChatAgentService agent, ILogger<ChatController> logger)
        {
            _agent = agent;
            _logger = logger;
        }

        [HttpPost("send")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Send(
            [FromBody] ChatRequest request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { error = "Message is required and must be under 4000 characters." });
            }

            try
            {
                var reply = await _agent.SendAsync(request, cancellationToken);
                return Json(reply);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The browser navigated away or aborted the fetch; nothing to report.
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                // The API key, the model call, or the database can all fail here. Log the
                // detail and hand the browser something safe to render.
                _logger.LogError(ex, "Chat request failed.");
                return StatusCode(500, new { error = "Something went wrong answering that. Please try again." });
            }
        }
    }
}
