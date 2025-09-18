using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Requires JWT token
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Get all active users (Admin only)
        /// </summary>
        [HttpGet]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult<List<UserDto>>> GetAllUsers()
        {
            try
            {
                var users = await _userService.GetAllUsersAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Create a new user (Admin only)
        /// </summary>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult<CreateUserResponseDto>> CreateUser([FromBody] CreateUserDto createUserDto)
        {
            try
            {
                // Additional validation for department
                if (string.IsNullOrWhiteSpace(createUserDto.Department) && createUserDto.Role != "Admin")
                {
                    return BadRequest(new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "Department is required for non-Admin users",
                        Errors = new List<string> { "Department is required for non-Admin users" }
                    });
                }

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "Invalid input data",
                        Errors = errors
                    });
                }

                // Get the current user (admin) who is creating this user
                var createdBy = User.FindFirst(ClaimTypes.Email)?.Value ?? "System";

                var result = await _userService.CreateUserAsync(createUserDto, createdBy);

                if (!result.Success)
                {
                    return BadRequest(result);
                }

                _logger.LogInformation($"New user created: {createUserDto.Email} by {createdBy}");
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CreateUser endpoint");
                return StatusCode(500, new CreateUserResponseDto
                {
                    Success = false,
                    Message = "Internal server error",
                    Errors = new List<string> { "An unexpected error occurred" }
                });
            }
        }

        /// <summary>
        /// Get user by ID (Manager or Admin)
        /// </summary>
        [HttpGet("{id}")]
        [Authorize(Policy = "ManagerOrAdmin")]
        public async Task<ActionResult<UserDto>> GetUser(string id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);
                if (user == null)
                    return NotFound(new { message = "User not found" });

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving user {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Update user (Admin only)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult> UpdateUser(string id, [FromBody] UpdateUserDto updateUserDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var modifiedBy = User.FindFirst(ClaimTypes.Email)?.Value ?? "System";
                var result = await _userService.UpdateUserAsync(id, updateUserDto, modifiedBy);

                if (!result)
                    return NotFound(new { message = "User not found or update failed" });

                return Ok(new { message = "User updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating user {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Deactivate user (Admin only)
        /// </summary>
        [HttpPost("{id}/deactivate")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult> DeactivateUser(string id)
        {
            try
            {
                var modifiedBy = User.FindFirst(ClaimTypes.Email)?.Value ?? "System";
                var result = await _userService.DeactivateUserAsync(id, modifiedBy);

                if (!result)
                    return NotFound(new { message = "User not found" });

                return Ok(new { message = "User deactivated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deactivating user {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Get available roles (Admin only)
        /// </summary>
        [HttpGet("roles")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult<List<string>>> GetRoles()
        {
            try
            {
                var roles = await _userService.GetAvailableRolesAsync();
                return Ok(roles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving roles");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Get departments (Manager or Admin)
        /// </summary>
        [HttpGet("departments")]
        [Authorize(Policy = "ManagerOrAdmin")]
        public async Task<ActionResult<List<string>>> GetDepartments()
        {
            try
            {
                var departments = await _userService.GetDepartmentsAsync();
                return Ok(departments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving departments");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("managers")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetManagers()
        {
            try
            {
                var managers = await _userService.GetUsersInRoleAsync("Manager");
                return Ok(managers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving managers");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("managers/by-department/{departmentName}")]
        [Authorize(Policy = "AdminOnly")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetManagersByDepartment(string departmentName)
        {
            try
            {
                var managers = await _userService.GetManagersByDepartmentAsync(departmentName);
                return Ok(managers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving managers for department {departmentName}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        }
}
