using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers
{
    [Route("api/travelrequests")]
    [ApiController]
    [Authorize]
    public class TravelRequestController : ControllerBase
    {
        private readonly ITravelRequestService _travelRequestService;
        private readonly ILogger<TravelRequestController> _logger;

        public TravelRequestController(ITravelRequestService travelRequestService, ILogger<TravelRequestController> logger)
        {
            _travelRequestService = travelRequestService;
            _logger = logger;
        }

        /// <summary>
        /// Get all requests for the current employee
        /// </summary>
        [HttpGet("my-requests")]
        public async Task<ActionResult<List<EmployeeRequestDto>>> GetMyRequests()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var requests = await _travelRequestService.GetUserTravelRequestsAsync(userId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving employee requests");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Create a new travel request
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<TravelRequestResponseDto>> CreateRequest([FromBody] CreateTravelRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new TravelRequestResponseDto
                    {
                        Success = false,
                        Message = "Invalid input data",
                        Errors = errors
                    });
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var result = await _travelRequestService.CreateTravelRequestAsync(request, userId);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating travel request");
                return StatusCode(500, new TravelRequestResponseDto
                {
                    Success = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Update an existing travel request (only when returned to employee)
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<ActionResponse>> UpdateRequest(int id, [FromBody] CreateTravelRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var success = await _travelRequestService.UpdateTravelRequestAsync(id, request, userId);

                if (!success)
                {
                    return BadRequest(new ActionResponse
                    {
                        Success = false,
                        Message = "Request not found or cannot be updated"
                    });
                }

                return Ok(new ActionResponse
                {
                    Success = true,
                    Message = "Travel request updated successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating travel request {id}");
                return StatusCode(500, new ActionResponse
                {
                    Success = false,
                    Message = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get detailed information about a specific request
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<EmployeeRequestDto>> GetRequestDetails(int id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var request = await _travelRequestService.GetTravelRequestByIdAsync(id, userId);
                if (request == null)
                    return NotFound(new { message = "Request not found" });

                return Ok(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving request details {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        /// <summary>
        /// Get request history for the current employee
        /// </summary>
        [HttpGet("history")]
        public async Task<ActionResult<List<EmployeeRequestDto>>> GetRequestHistory()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var requests = await _travelRequestService.GetUserTravelRequestsAsync(userId);
                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving employee request history");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("{id}/upload-document")]
        public async Task<ActionResult<ActionResponse>> UploadDocument(int id, IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new ActionResponse { Success = false, Message = "No file uploaded" });

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var result = await _travelRequestService.UploadDocumentAsync(id, userId, file);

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

        /// <summary>
        /// Cancel a pending request
        /// </summary>
        [HttpPost("{id}/cancel")]
        public async Task<ActionResult<ActionResponse>> CancelRequest(int id, [FromBody] ActionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized();

                var success = await _travelRequestService.CancelTravelRequestAsync(id, userId);

                if (!success)
                {
                    return BadRequest(new ActionResponse
                    {
                        Success = false,
                        Message = "Request not found or cannot be cancelled"
                    });
                }

                return Ok(new ActionResponse
                {
                    Success = true,
                    Message = "Request cancelled successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling request {id}");
                return StatusCode(500, new ActionResponse
                {
                    Success = false,
                    Message = "Internal server error"
                });
            }
        }
    }
}
