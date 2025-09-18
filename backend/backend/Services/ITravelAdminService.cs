using backend.Models.DTOs;

namespace backend.Services
{
    public interface ITravelAdminService
    {
        Task<List<TravelAdminRequestDto>> GetUnassignedRequestsAsync();
        Task<List<TravelAdminRequestDto>> GetMyRequestsAsync(string travelAdminId);
        Task<TravelAdminRequestDto?> GetRequestDetailsAsync(int requestId);
        Task<ActionResponse> TakeRequestAsync(int requestId, string travelAdminId, ActionDto dto);
        Task<ActionResponse> UploadDocumentAsync(int requestId, string travelAdminId, IFormFile file, UploadDocumentDto dto);
        Task<ActionResponse> ReturnToManagerAsync(int requestId, string travelAdminId, ActionDto dto);
        Task<ActionResponse> ReturnToEmployeeAsync(int requestId, string travelAdminId, ActionDto dto);
        Task<ActionResponse> CompleteRequestAsync(int requestId, string travelAdminId, ActionDto dto);
        Task<TravelAdminDashboardStats> GetDashboardStatsAsync(string travelAdminId);
        Task<List<TravelAdminRequestDto>> GetHistoryRequestsAsync();
    }
}
