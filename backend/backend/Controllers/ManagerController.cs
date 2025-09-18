using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "ManagerOrAdmin")]
    public class ManagerController : ControllerBase
    {
        private readonly IManagerService _managerService;
        private readonly ILogger<ManagerController> _logger;

        public ManagerController(IManagerService managerService, ILogger<ManagerController> logger)
        {
            _managerService = managerService;
            _logger = logger;
        }

        [HttpGet("assigned-requests")]
        public async Task<ActionResult<List<ManagerRequestDto>>> GetAssignedRequests()
        {
            try
            {
                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var requests = await _managerService.GetAssignedRequestsAsync(managerId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving manager requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("returned-requests")]
        public async Task<ActionResult<List<ManagerRequestDto>>> GetReturnedRequests()
        {
            try
            {
                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var requests = await _managerService.GetReturnedRequestsAsync(managerId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving returned requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("dashboard-stats")]
        public async Task<ActionResult<ManagerDashboardStats>> GetDashboardStats()
        {
            try
            {
                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var stats = await _managerService.GetDashboardStatsAsync(managerId);
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving manager stats");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/approve")]
        public async Task<ActionResult<ActionResponse>> ApproveRequest(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var result = await _managerService.ApproveRequestAsync(id, managerId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error approving request {id}");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/disapprove")]
        public async Task<ActionResult<ActionResponse>> DisapproveRequest(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var result = await _managerService.DisapproveRequestAsync(id, managerId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error disapproving request {id}");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/return-to-employee")]
        public async Task<ActionResult<ActionResponse>> ReturnToEmployee(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var result = await _managerService.ReturnToEmployeeAsync(id, managerId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error returning request {id} to employee");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpGet("request-details/{id}")]
        public async Task<ActionResult<ManagerRequestDto>> GetRequestDetails(int id)
        {
            try
            {
                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var request = await _managerService.GetRequestDetailsAsync(id, managerId);
                if (request == null)
                    return NotFound();

                return Ok(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving request details {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("request-history")]
        public async Task<ActionResult<List<ManagerRequestDto>>> GetRequestHistory()
        {
            try
            {
                var managerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(managerId))
                    return Unauthorized();

                var requests = await _managerService.GetRequestHistoryAsync(managerId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving manager request history");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}
