using ECommerce.Api.Models;

namespace ECommerce.Api.Repositories.Interfaces;

public interface IUserRepository
{
    Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail);

    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail);

    Task AddAsync(User user);
}