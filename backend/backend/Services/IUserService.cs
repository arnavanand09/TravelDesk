using backend.Models.DTOs;

namespace backend.Services
{
    public interface IUserService
    {
        Task<List<UserDto>> GetAllUsersAsync();
        Task<UserDto?> GetUserByIdAsync(string userId);
        Task<CreateUserResponseDto> CreateUserAsync(CreateUserDto createUserDto, string createdBy);
        Task<bool> UpdateUserAsync(string userId, UpdateUserDto updateUserDto, string modifiedBy);
        Task<bool> DeactivateUserAsync(string userId, string modifiedBy);
        Task<bool> ActivateUserAsync(string userId, string modifiedBy);
        Task<List<string>> GetAvailableRolesAsync();
        Task<List<string>> GetDepartmentsAsync();
        Task<IEnumerable<UserDto>> GetUsersInRoleAsync(string roleName);
        Task<IEnumerable<UserDto>> GetManagersByDepartmentAsync(string departmentName);
        }
}
