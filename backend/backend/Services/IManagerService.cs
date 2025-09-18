using backend.Models.DTOs;

namespace backend.Services
{
    public interface IManagerService
    {
        Task<List<ManagerRequestDto>> GetAssignedRequestsAsync(string managerId);
        Task<List<ManagerRequestDto>> GetReturnedRequestsAsync(string managerId);
        Task<ManagerRequestDto?> GetRequestDetailsAsync(int requestId, string managerId);
        Task<ActionResponse> ApproveRequestAsync(int requestId, string managerId, ActionDto dto);
        Task<ActionResponse> DisapproveRequestAsync(int requestId, string managerId, ActionDto dto);
        Task<ActionResponse> ReturnToEmployeeAsync(int requestId, string managerId, ActionDto dto);
        Task<ManagerDashboardStats> GetDashboardStatsAsync(string managerId);
        Task<List<ManagerRequestDto>> GetRequestHistoryAsync(string managerId);
    }
}
