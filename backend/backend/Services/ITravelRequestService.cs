using backend.Models.DTOs;

namespace backend.Services
{
    public interface ITravelRequestService
    {
        Task<List<EmployeeRequestDto>> GetUserTravelRequestsAsync(string userId);
        Task<TravelRequestResponseDto> CreateTravelRequestAsync(CreateTravelRequestDto request, string userId);
        Task<EmployeeRequestDto?> GetTravelRequestByIdAsync(int requestId, string userId);
        Task<bool> UpdateTravelRequestAsync(int requestId, CreateTravelRequestDto request, string userId);
        Task<bool> CancelTravelRequestAsync(int requestId, string userId);
        Task<ActionResponse> UploadDocumentAsync(int requestId, string userId, IFormFile file);
        Task<List<EmployeeRequestDto>> GetAllTravelRequestsAsync();
        Task<bool> ApproveTravelRequestAsync(int requestId, string approvedBy, string? comments);
        Task<bool> RejectTravelRequestAsync(int requestId, string rejectedBy, string comments);
    }
}
