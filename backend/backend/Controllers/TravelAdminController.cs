using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "TravelAdminOnly")]
    public class TravelAdminController : ControllerBase
    {
        private readonly ITravelAdminService _travelAdminService;
        private readonly ILogger<TravelAdminController> _logger;

        public TravelAdminController(ITravelAdminService travelAdminService, ILogger<TravelAdminController> logger)
        {
            _travelAdminService = travelAdminService;
            _logger = logger;
        }

        [HttpGet("unassigned-requests")]
        public async Task<ActionResult<List<TravelAdminRequestDto>>> GetUnassignedRequests()
        {
            try
            {
                var requests = await _travelAdminService.GetUnassignedRequestsAsync();
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving unassigned requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("my-requests")]
        public async Task<ActionResult<List<TravelAdminRequestDto>>> GetMyRequests()
        {
            try
            {
                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var requests = await _travelAdminService.GetMyRequestsAsync(travelAdminId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving travel admin requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("dashboard-stats")]
        public async Task<ActionResult<TravelAdminDashboardStats>> GetDashboardStats()
        {
            try
            {
                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var stats = await _travelAdminService.GetDashboardStatsAsync(travelAdminId);
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving travel admin stats");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/take")]
        public async Task<ActionResult<ActionResponse>> TakeRequest(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var result = await _travelAdminService.TakeRequestAsync(id, travelAdminId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error taking request {id}");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/upload-document")]
        public async Task<ActionResult<ActionResponse>> UploadDocument(int id,
            IFormFile file, [FromForm] UploadDocumentDto dto)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new ActionResponse { Success = false, Message = "No file uploaded" });

                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var result = await _travelAdminService.UploadDocumentAsync(id, travelAdminId, file, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading document for request {id}");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpPost("requests/{id}/return-to-manager")]
        public async Task<ActionResult<ActionResponse>> ReturnToManager(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var result = await _travelAdminService.ReturnToManagerAsync(id, travelAdminId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error returning request {id} to manager");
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

                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var result = await _travelAdminService.ReturnToEmployeeAsync(id, travelAdminId, dto);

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

        [HttpPost("requests/{id}/complete")]
        public async Task<ActionResult<ActionResponse>> CompleteRequest(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var travelAdminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(travelAdminId))
                    return Unauthorized();

                var result = await _travelAdminService.CompleteRequestAsync(id, travelAdminId, dto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error completing request {id}");
                return StatusCode(500, new ActionResponse { Success = false, Message = "Internal server error" });
            }
        }

        [HttpGet("request-details/{id}")]
        public async Task<ActionResult<TravelAdminRequestDto>> GetRequestDetails(int id)
        {
            try
            {
                var request = await _travelAdminService.GetRequestDetailsAsync(id);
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

        [HttpGet("history-requests")]
        public async Task<ActionResult<List<TravelAdminRequestDto>>> GetHistoryRequests()
        {
            try
            {
                var requests = await _travelAdminService.GetHistoryRequestsAsync();
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving history requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}
