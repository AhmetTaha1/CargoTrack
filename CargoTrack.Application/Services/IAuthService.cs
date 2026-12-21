using CargoTrack.Application.DTOs;

namespace CargoTrack.Application.Services;


public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request);
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<UserResponse> CreateStaffAsync(CreateUserRequest request);

}