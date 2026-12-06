using ECommerce.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.UnitTests;

public class ApplicationDbContextTests
{
    [Fact]
    public void DbContext_CanBeCreated()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);

        // Assert
        Assert.NotNull(context);
        Assert.NotNull(context.Users);
        Assert.NotNull(context.Products);
        Assert.NotNull(context.Categories);
        Assert.NotNull(context.Carts);
        Assert.NotNull(context.Orders);
    }

    [Fact]
    public void DbContext_ContainsAllNineEntitySets()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.User)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Category)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Product)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Cart)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.CartItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Order)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.OrderItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Payment)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ECommerce.Api.Models.Inventory)));
    }
}