
using System.IdentityModel.Tokens.Jwt;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ECommerce.UnitTests.Services;

public class JwtServiceTests
{
    private const string TestKey =
        "TestSigningKeyForECommerceApi12345678901234567890";

    private readonly JwtService _service;

    public JwtServiceTests()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "ECommerce.Api",
            ["Jwt:Audience"] = "ECommerce.Angular",
            ["Jwt:Key"] = TestKey
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        _service = new JwtService(configuration);
    }

    [Fact]
    public void GenerateToken_ShouldContainExpectedClaims()
    {
        var user = new User
        {
            UserId = 1,
            FullName = "Test Customer",
            Email = "customer.test@example.com",
            Role = UserRole.Customer
        };

        var (accessToken, expiresAt) = _service.GenerateToken(user);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(accessToken);

        Assert.Equal("1", token.Subject);
        Assert.Equal(
            "customer.test@example.com",
            token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);

        Assert.Equal(
            "Customer",
            token.Claims.First(c => c.Type == "role").Value);

        Assert.False(string.IsNullOrWhiteSpace(
            token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value));

        Assert.Equal("ECommerce.Api", token.Issuer);
        Assert.Contains("ECommerce.Angular", token.Audiences);
        Assert.True(expiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void GenerateToken_ShouldRejectSigningKeyShorterThan32Bytes()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "ECommerce.Api",
            ["Jwt:Audience"] = "ECommerce.Angular",
            ["Jwt:Key"] = "short-key"
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var service = new JwtService(configuration);

        var user = new User
        {
            UserId = 1,
            Email = "customer.test@example.com"
        };

        Assert.Throws<InvalidOperationException>(
            () => service.GenerateToken(user));
    }
}
