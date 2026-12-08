
using ECommerce.Api.DTOs.Auth;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories.Interfaces;
using ECommerce.Api.Services;
using ECommerce.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace ECommerce.UnitTests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _repositoryMock;
    private readonly Mock<IJwtService> _jwtServiceMock;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _repositoryMock = new Mock<IUserRepository>();
        _jwtServiceMock = new Mock<IJwtService>();
        _passwordHasher = new PasswordHasher<User>();

        _service = new AuthService(
            _repositoryMock.Object,
            _passwordHasher,
            _jwtServiceMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_ShouldRegisterCustomer_WhenEmailIsUnique()
    {
        var dto = new RegisterRequestDto
        {
            FullName = " Arjhun ",
            Email = " User@Example.com ",
            Password = "SecurePass123"
        };

        _repositoryMock
            .Setup(r => r.ExistsByNormalizedEmailAsync("USER@EXAMPLE.COM"))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => user.UserId = 1)
            .Returns(Task.CompletedTask);

        var result = await _service.RegisterAsync(dto);

        Assert.Equal(1, result.UserId);
        Assert.Equal("Arjhun", result.FullName);
        Assert.Equal("User@Example.com", result.Email);
        Assert.Equal("Customer", result.Role);

        _repositoryMock.Verify(
            r => r.AddAsync(It.Is<User>(user =>
                user.NormalizedEmail == "USER@EXAMPLE.COM" &&
                user.Role == UserRole.Customer &&
                !string.IsNullOrWhiteSpace(user.PasswordHash))),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ShouldHashPassword_WhenRegistering()
    {
        User? savedUser = null;

        var dto = new RegisterRequestDto
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "SecurePass123"
        };

        _repositoryMock
            .Setup(r => r.ExistsByNormalizedEmailAsync("TEST@EXAMPLE.COM"))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => savedUser = user)
            .Returns(Task.CompletedTask);

        await _service.RegisterAsync(dto);

        Assert.NotNull(savedUser);
        Assert.NotEqual(dto.Password, savedUser.PasswordHash);

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            savedUser,
            savedUser.PasswordHash,
            dto.Password);

        Assert.Equal(
            PasswordVerificationResult.Success,
            verificationResult);
    }

    [Fact]
    public async Task RegisterAsync_ShouldRejectDuplicateEmail()
    {
        var dto = new RegisterRequestDto
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "SecurePass123"
        };

        _repositoryMock
            .Setup(r => r.ExistsByNormalizedEmailAsync("TEST@EXAMPLE.COM"))
            .ReturnsAsync(true);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.RegisterAsync(dto));

        Assert.Equal(
            "An account with this email already exists.",
            exception.Message);

        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<User>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnToken_WhenCredentialsAreValid()
    {
        var user = new User
        {
            UserId = 1,
            FullName = "Test Customer",
            Email = "customer.test@example.com",
            NormalizedEmail = "CUSTOMER.TEST@EXAMPLE.COM",
            Role = UserRole.Customer
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            "Test@12345");

        var expectedExpiry = DateTime.UtcNow.AddMinutes(30);

        _repositoryMock
            .Setup(r => r.GetByNormalizedEmailAsync(
                "CUSTOMER.TEST@EXAMPLE.COM"))
            .ReturnsAsync(user);

        _jwtServiceMock
            .Setup(j => j.GenerateToken(user))
            .Returns(("test.jwt.token", expectedExpiry));

        var result = await _service.LoginAsync(new LoginRequestDto
        {
            Email = " CUSTOMER.TEST@example.com ",
            Password = "Test@12345"
        });

        Assert.Equal("test.jwt.token", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(1, result.UserId);
        Assert.Equal("Test Customer", result.FullName);
        Assert.Equal("customer.test@example.com", result.Email);
        Assert.Equal("Customer", result.Role);
        Assert.Equal(expectedExpiry, result.ExpiresAt);

        _jwtServiceMock.Verify(
            j => j.GenerateToken(user),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldReject_WhenPasswordIsIncorrect()
    {
        var user = new User
        {
            UserId = 1,
            FullName = "Test Customer",
            Email = "customer.test@example.com",
            NormalizedEmail = "CUSTOMER.TEST@EXAMPLE.COM",
            Role = UserRole.Customer
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            "CorrectPassword123");

        _repositoryMock
            .Setup(r => r.GetByNormalizedEmailAsync(
                "CUSTOMER.TEST@EXAMPLE.COM"))
            .ReturnsAsync(user);

        var exception =
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _service.LoginAsync(new LoginRequestDto
                {
                    Email = user.Email,
                    Password = "WrongPassword123"
                }));

        Assert.Equal("Invalid email or password.", exception.Message);

        _jwtServiceMock.Verify(
            j => j.GenerateToken(It.IsAny<User>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReject_WhenEmailDoesNotExist()
    {
        _repositoryMock
            .Setup(r => r.GetByNormalizedEmailAsync(
                "UNKNOWN@EXAMPLE.COM"))
            .ReturnsAsync((User?)null);

        var exception =
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _service.LoginAsync(new LoginRequestDto
                {
                    Email = "unknown@example.com",
                    Password = "SomePassword123"
                }));

        Assert.Equal("Invalid email or password.", exception.Message);

        _jwtServiceMock.Verify(
            j => j.GenerateToken(It.IsAny<User>()),
            Times.Never);
    }
}
