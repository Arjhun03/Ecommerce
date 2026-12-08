using ECommerce.Api.DTOs.Auth;

namespace ECommerce.Api.Services.Interfaces;

public interface IAuthService
{
    Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto dto);

    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
}