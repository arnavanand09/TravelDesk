using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginDto loginDto)
        {
            _logger.LogInformation($"Login request received for: {loginDto.Email}");

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Login request with invalid model state");
                return BadRequest(new LoginResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            var result = await _authService.LoginAsync(loginDto);

            if (!result.Success)
            {
                _logger.LogWarning($"Login failed for: {loginDto.Email}");
                return Unauthorized(result);
            }

            _logger.LogInformation($"Login successful for: {loginDto.Email}");
            return Ok(result);
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            // In JWT, logout is handled client-side by removing the token
            // You could implement token blacklisting here if needed
            return Ok(new { success = true, message = "Logged out successfully" });
        }
    }
}
