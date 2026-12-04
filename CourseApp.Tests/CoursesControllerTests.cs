using System.Security.Claims;
using CourseApp.Api.Controllers;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CourseApp.Tests;

public class CoursesControllerTests
{
    private readonly Mock<ICourseRepository> _repository = new();
    private readonly CoursesController _controller;

    public CoursesControllerTests()
    {
        var teacher = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "Meera"),
            new Claim(ClaimTypes.Role, Roles.Teacher)
        }, "Test"));

        _controller = new CoursesController(_repository.Object, NullLogger<CoursesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = teacher } }
        };
    }

    [Fact]
    public async Task GetAll_ReturnsCourses()
    {
        // Arrange
        var courses = new List<Course> { new() { CourseId = 1, CourseCode = "CS101" } };
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(courses);

        // Act
        var result = await _controller.GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(courses, ok.Value);
    }

    [Fact]
    public async Task Create_ValidRequest_SavesTrimmedCourseForSignedInTeacher()
    {
        _repository.Setup(r => r.CreateAsync(It.IsAny<Course>())).ReturnsAsync(10);

        var result = await _controller.Create(TestData.ValidRequest());

        var created = Assert.IsType<CreatedResult>(result);
        var course = Assert.IsType<Course>(created.Value);
        Assert.Equal(10, course.CourseId);
        Assert.Equal("CS101", course.CourseCode);
        Assert.Equal(7, course.CreatedBy);
    }

    [Fact]
    public async Task Create_NullRequest_ReturnsBadRequestWithoutCallingRepository()
    {
        var result = await _controller.Create(null);

        Assert.IsType<BadRequestObjectResult>(result);
        _repository.Verify(r => r.CreateAsync(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    public async Task Create_DuplicateCode_ReturnsConflict()
    {
        _repository.Setup(r => r.CreateAsync(It.IsAny<Course>())).ThrowsAsync(new DuplicateRecordException());

        var result = await _controller.Create(TestData.ValidRequest());

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Update_ExistingCourse_ReturnsUpdatedCourse()
    {
        var saved = new Course { CourseId = 3, CourseCode = "CS101" };
        _repository.Setup(r => r.UpdateAsync(It.Is<Course>(c => c.CourseId == 3))).ReturnsAsync(true);
        _repository.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(saved);

        var result = await _controller.Update(3, TestData.ValidRequest());

        Assert.Same(saved, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Update_MissingCourse_ReturnsNotFound()
    {
        _repository.Setup(r => r.UpdateAsync(It.IsAny<Course>())).ReturnsAsync(false);

        var result = await _controller.Update(99, TestData.ValidRequest());

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Delete_ExistingCourse_ReturnsNoContent()
    {
        _repository.Setup(r => r.DeleteAsync(3)).ReturnsAsync(true);

        var result = await _controller.Delete(3);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_MissingCourse_ReturnsNotFound()
    {
        _repository.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Delete_InvalidId_ReturnsBadRequest(int id)
    {
        var result = await _controller.Delete(id);

        Assert.IsType<BadRequestObjectResult>(result);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetAll_SqlException_ReturnsServerError()
    {
        _repository.Setup(r => r.GetAllAsync()).ThrowsAsync(TestData.SqlError());

        var result = await _controller.GetAll();

        Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task Delete_SqlException_ReturnsServerError()
    {
        _repository.Setup(r => r.DeleteAsync(3)).ThrowsAsync(TestData.SqlError());

        var result = await _controller.Delete(3);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
    }
}
