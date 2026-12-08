using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsByNormalizedEmailAsync(
        string normalizedEmail)
    {
        return await _context.Users.AnyAsync(
            u => u.NormalizedEmail == normalizedEmail);
    }

    public async Task<User?> GetByNormalizedEmailAsync(
        string normalizedEmail)
    {
        return await _context.Users
            .SingleOrDefaultAsync(
                u => u.NormalizedEmail == normalizedEmail);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }
}