using ECommerce.Api.Models;

namespace ECommerce.Api.Services.Interfaces;

public interface IJwtService
{
    (string AccessToken, DateTime ExpiresAt) GenerateToken(User user);
}