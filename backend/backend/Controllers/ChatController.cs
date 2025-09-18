using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [EnableCors("AllowAngularApp")]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IChatService chatService, ILogger<ChatController> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }

        [HttpPost]
        [AllowAnonymous] // Allow anonymous access for chatbot
        public async Task<IActionResult> PostMessage([FromBody] ChatRequest request)
        {
            try
            {
                // Log request details
                _logger.LogInformation("Chat request received from IP: {IP}",
                    Request.HttpContext.Connection.RemoteIpAddress?.ToString());

                // Validate request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid chat request received: {ModelState}",
                        string.Join(", ", ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))));
                    return BadRequest(new { error = "Invalid request format" });
                }

                if (string.IsNullOrWhiteSpace(request.Message))
                {
                    _logger.LogWarning("Empty message received in chat request");
                    return BadRequest(new { error = "Message cannot be empty" });
                }

                // Get user context (if authenticated)
                var userInfo = GetUserContext();
                _logger.LogInformation("Processing chat message from {UserType}: {MessageLength} characters",
                    userInfo.IsAuthenticated ? $"user {userInfo.Email}" : "anonymous user",
                    request.Message.Length);

                // Enhance the system message based on user context
                var enhancedMessage = EnhanceMessageWithContext(request.Message, userInfo);

                // Call Azure OpenAI service
                var response = await _chatService.GetChatCompletionAsync(enhancedMessage);

                _logger.LogInformation("Successfully processed chat message for {UserType}",
                    userInfo.IsAuthenticated ? $"user {userInfo.Email}" : "anonymous user");

                // Return response in the format expected by frontend
                return Ok(new
                {
                    response = response,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error processing chat message");
                return StatusCode(500, new
                {
                    error = "I'm having trouble processing your request right now. Please try again."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing chat message");
                return StatusCode(500, new
                {
                    error = "An unexpected error occurred. Please try again later."
                });
            }
        }

        [HttpGet("health")]
        [AllowAnonymous]
        public IActionResult HealthCheck()
        {
            try
            {
                return Ok(new
                {
                    status = "Healthy",
                    timestamp = DateTime.UtcNow,
                    service = "TravelDesk Chat API",
                    version = "1.0.0",
                    authentication = "Optional"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Health check failed");
                return StatusCode(503, new
                {
                    status = "Unhealthy",
                    timestamp = DateTime.UtcNow,
                    error = ex.Message
                });
            }
        }

        private UserContext GetUserContext()
        {
            var context = new UserContext();

            if (User.Identity?.IsAuthenticated == true)
            {
                context.IsAuthenticated = true;
                context.Email = User.FindFirst(ClaimTypes.Email)?.Value;
                context.Name = User.FindFirst(ClaimTypes.Name)?.Value;
                context.Role = User.FindFirst(ClaimTypes.Role)?.Value;
                context.Department = User.FindFirst("Department")?.Value;
            }

            return context;
        }

        private string EnhanceMessageWithContext(string originalMessage, UserContext userContext)
        {
            if (!userContext.IsAuthenticated)
            {
                // For anonymous users, provide general travel assistance
                return $"As a TravelDesk Assistant, help with this travel-related query: {originalMessage}";
            }

            // For authenticated users, provide personalized assistance
            var contextualInfo = $"User: {userContext.Name} ({userContext.Email}) from {userContext.Department} department";

            return $"As a TravelDesk Assistant helping {contextualInfo}, provide personalized travel assistance for: {originalMessage}";
        }
    }

    public class ChatRequest
    {
        [Required]
        [StringLength(500, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 500 characters")]
        public string Message { get; set; } = string.Empty;
    }

    public class UserContext
    {
        public bool IsAuthenticated { get; set; } = false;
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Role { get; set; }
        public string? Department { get; set; }
    }
}