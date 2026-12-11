using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly ApplicationDbContext _context;

    public InventoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Inventory>> GetAllAsync(bool lowStockOnly = false)
    {
        IQueryable<Inventory> query = _context.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
                .ThenInclude(p => p.Category);

        if (lowStockOnly)
        {
            query = query.Where(i => i.StockQuantity <= i.ReorderLevel);
        }

        return await query
            .OrderBy(i => i.StockQuantity)
            .ThenBy(i => i.Product.ProductName)
            .ToListAsync();
    }

    public async Task<Inventory?> GetByProductIdAsync(int productId)
    {
        return await _context.Inventories
            .Include(i => i.Product)
                .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(i => i.ProductId == productId);
    }

    public async Task<Inventory> CreateAsync(Inventory inventory)
    {
        await _context.Inventories.AddAsync(inventory);
        await _context.SaveChangesAsync();
        return inventory;
    }

    public async Task UpdateAsync(Inventory inventory)
    {
        _context.Inventories.Update(inventory);
        await _context.SaveChangesAsync();
    }
}
