using CourseApp.Api.Controllers;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using CourseApp.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CourseApp.Tests;

public class AuthControllerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _controller = new AuthController(_users.Object, _tokens.Object, _hasher, NullLogger<AuthController>.Instance);
    }

    [Fact]
    public async Task Register_StoresHashedPasswordNotPlainText()
    {
        User? saved = null;
        _users.Setup(u => u.CreateAsync(It.IsAny<User>())).Callback<User>(u => saved = u).ReturnsAsync(1);

        await _controller.Register(new RegisterRequest
        {
            Name = "Asha",
            DateOfBirth = new DateTime(2000, 1, 1),
            Designation = Roles.Student,
            Email = "Asha@Example.com",
            Password = "Secret123!"
        });

        Assert.NotNull(saved);
        Assert.Equal("asha@example.com", saved.Email);
        Assert.NotEqual("Secret123!", saved.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            _hasher.VerifyHashedPassword(saved, saved.PasswordHash, "Secret123!"));
    }

    [Fact]
    public async Task Register_FutureDateOfBirth_ReturnsBadRequest()
    {
        var result = await _controller.Register(new RegisterRequest
        {
            Name = "Asha",
            DateOfBirth = DateTime.Today.AddDays(1),
            Designation = Roles.Student,
            Email = "asha@example.com",
            Password = "Secret123!"
        });

        Assert.IsType<BadRequestObjectResult>(result);
        _users.Verify(u => u.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsTokenAndRole()
    {
        var user = new User { Name = "Meera", Email = "meera@example.com", Designation = Roles.Teacher };
        user.PasswordHash = _hasher.HashPassword(user, "Secret123!");
        _users.Setup(u => u.GetByEmailAsync("meera@example.com")).ReturnsAsync(user);
        _tokens.Setup(t => t.CreateToken(user)).Returns("jwt-token");

        var result = await _controller.Login(new LoginRequest { Email = "meera@example.com", Password = "Secret123!" });

        var response = Assert.IsType<LoginResponse>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal("jwt-token", response.Token);
        Assert.Equal(Roles.Teacher, response.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var user = new User { Email = "meera@example.com" };
        user.PasswordHash = _hasher.HashPassword(user, "Secret123!");
        _users.Setup(u => u.GetByEmailAsync("meera@example.com")).ReturnsAsync(user);

        var result = await _controller.Login(new LoginRequest { Email = "meera@example.com", Password = "wrong" });

        Assert.IsType<UnauthorizedObjectResult>(result);
        _tokens.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }
}
