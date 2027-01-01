using ForexRateAlerter.Core.DTOs;
using ForexRateAlerter.Core.Models;

namespace ForexRateAlerter.Core.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Token, UserResponseDto? User, string Error)> LoginAsync(LoginDto loginDto);
        Task<(bool Success, UserResponseDto? User, string Error)> RegisterAsync(RegisterDto registerDto);
        Task<(bool Success, UserResponseDto? User, string Error)> CreateAdminAsync(RegisterDto registerDto);
        Task<UserResponseDto?> GetUserByIdAsync(int userId);
        /// <summary>Emails a reset link if the address has an active account. Says nothing about whether it does.</summary>
        Task RequestPasswordResetAsync(string email);
        Task<(bool Success, string Error)> ResetPasswordAsync(string token, string newPassword);
        string GenerateJwtToken(User user);
    }
}
