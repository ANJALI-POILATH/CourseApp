using CourseApp.Api.Controllers;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CourseApp.Tests;

public class UsersControllerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly UsersController _controller;

    public UsersControllerTests()
    {
        _controller = new UsersController(_users.Object, new PasswordHasher<User>(), NullLogger<UsersController>.Instance);
    }

    [Fact]
    public async Task Delete_TeacherWithCourses_ReturnsConflict()
    {
        _users.Setup(u => u.DeleteAsync(2)).ThrowsAsync(new RecordInUseException());

        Assert.IsType<ConflictObjectResult>(await _controller.Delete(2));
    }

    [Fact]
    public async Task Update_MissingUser_ReturnsNotFound()
    {
        _users.Setup(u => u.UpdateAsync(It.IsAny<User>())).ReturnsAsync(false);

        var result = await _controller.Update(99, new UpdateUserRequest
        {
            Name = "x", DateOfBirth = new DateTime(2000, 1, 1), Email = "x@example.com"
        });

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
