using ECommerce.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ECommerce.UnitTests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"ECommerceIntegration_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=IntegrationTest;");
        builder.UseSetting("Jwt:Issuer", "ECommerceIntegrationTestIssuer");
        builder.UseSetting("Jwt:Audience", "ECommerceIntegrationTestAudience");
        builder.UseSetting("Jwt:Key", "ThisIsASuperSecretIntegrationTestKeyWith32PlusBytes!");
        builder.UseSetting("Admin:Email", "admin@integration.test");
        builder.UseSetting("Admin:Password", "AdminPass123!");
        builder.UseSetting("Admin:FullName", "Integration Admin");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
