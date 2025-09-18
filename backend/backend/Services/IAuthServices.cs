using backend.Models.DTOs;

namespace backend.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginDto loginDto);
        Task<string> GenerateJwtTokenAsync(string userId, string email, string role, string firstName, string lastName);
    }
}
