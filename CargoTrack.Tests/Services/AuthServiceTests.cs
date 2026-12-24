using CargoTrack.Application.DTOs;
using CargoTrack.Application.Exceptions;
using CargoTrack.Application.Interfaces;
using CargoTrack.Application.Services;
using CargoTrack.Domain.Entities;
using Moq;

namespace CargoTrack.Tests.Services;

public class AuthServiceTests
{
    private const string Password = "Sifre12345";

    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_users.Object, _hasher.Object, _tokens.Object);
    }

    [Fact]
    public async Task RegisterAsync_EmailAlreadyExists_ThrowsConflict()
    {
        _users.Setup(u => u.EmailExistsAsync("ali@gmail.com")).ReturnsAsync(true);

        var act = () => _service.RegisterAsync(new RegisterRequest { Email = "ali@gmail.com", Password = Password });

        await Assert.ThrowsAsync<ConflictException>(act);
        _users.Verify(u => u.Add(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_EmailWithSpacesAndCapitals_IsNormalized()
    {
        var result = await _service.RegisterAsync(new RegisterRequest { Email = "  Ali@Gmail.COM ", Password = Password });

        Assert.Equal("ali@gmail.com", result.Email);
        _users.Verify(u => u.EmailExistsAsync("ali@gmail.com"), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_NewUser_IsAlwaysCustomer()
    {
        var result = await _service.RegisterAsync(new RegisterRequest { Email = "ali@gmail.com", Password = Password });

        Assert.Equal(UserRole.Customer, result.Role);
        _users.Verify(u => u.Add(It.Is<User>(user => user.Role == UserRole.Customer)), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_NewUser_StoresHashNotPlainPassword()
    {
        _hasher.Setup(h => h.Hash(It.IsAny<User>(), Password)).Returns("hashed-password");

        await _service.RegisterAsync(new RegisterRequest { Email = "ali@gmail.com", Password = Password });

        _users.Verify(u => u.Add(It.Is<User>(user => user.PasswordHash == "hashed-password")), Times.Once);
        _users.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsToken()
    {
        var user = new User { Email = "ali@gmail.com", Role = UserRole.Courier };
        _users.Setup(u => u.GetByEmailAsync("ali@gmail.com")).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify(user, Password)).Returns(true);
        _tokens.Setup(t => t.CreateToken(user)).Returns("jwt-token");

        var result = await _service.LoginAsync(new LoginRequest { Email = "Ali@Gmail.com", Password = Password });

        Assert.Equal("jwt-token", result.Token);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorized()
    {
        var user = new User { Email = "ali@gmail.com" };
        _users.Setup(u => u.GetByEmailAsync("ali@gmail.com")).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify(user, It.IsAny<string>())).Returns(false);

        var act = () => _service.LoginAsync(new LoginRequest { Email = "ali@gmail.com", Password = "yanlis-sifre" });

        await Assert.ThrowsAsync<UnauthorizedException>(act);
        _tokens.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsSameErrorAsWrongPassword()
    {
        var user = new User { Email = "ali@gmail.com" };
        _users.Setup(u => u.GetByEmailAsync("ali@gmail.com")).ReturnsAsync(user);
        _users.Setup(u => u.GetByEmailAsync("yok@gmail.com")).ReturnsAsync((User?)null);
        _hasher.Setup(h => h.Verify(user, It.IsAny<string>())).Returns(false);

        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _service.LoginAsync(new LoginRequest { Email = "ali@gmail.com", Password = "yanlis-sifre" }));
        var unknownEmail = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _service.LoginAsync(new LoginRequest { Email = "yok@gmail.com", Password = Password }));

        Assert.Equal(wrongPassword.Message, unknownEmail.Message);
    }
}
