using System.Security.Claims;
using CourseApp.Api.Controllers;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CourseApp.Tests;

public class CourseworkControllerTests
{
    private readonly Mock<ICourseworkRepository> _repository = new();

    private CourseworkController ControllerFor(string role)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Role, role)
        }, "Test"));

        return new CourseworkController(_repository.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    private static MarksRequest Marks(decimal score) => new()
    {
        ExamName = "Midterm",
        MaxScore = 100,
        Entries = new() { new MarkEntry { StudentId = 1, Score = score } }
    };

    [Fact]
    public async Task Teacher_CannotSaveMarksForAnotherTeachersCourse()
    {
        _repository.Setup(r => r.TeachesAsync(5, 7)).ReturnsAsync(false);

        var result = await ControllerFor(Roles.Teacher).SaveMarks(5, Marks(50));

        Assert.IsType<ForbidResult>(result);
        _repository.Verify(r => r.SaveMarksAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<decimal>(),
            It.IsAny<IEnumerable<MarkEntry>>()), Times.Never);
    }

    [Fact]
    public async Task Teacher_CanSaveMarksForOwnCourse()
    {
        _repository.Setup(r => r.TeachesAsync(5, 7)).ReturnsAsync(true);

        var result = await ControllerFor(Roles.Teacher).SaveMarks(5, Marks(50));

        Assert.IsType<NoContentResult>(result);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task SaveMarks_ScoreOutOfRange_ReturnsBadRequest(int score)
    {
        var result = await ControllerFor(Roles.Admin).SaveMarks(5, Marks(score));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SaveAttendance_FutureDate_ReturnsBadRequest()
    {
        var request = new AttendanceRequest
        {
            Date = DateTime.Today.AddDays(1),
            Entries = new() { new AttendanceEntry { StudentId = 1, IsPresent = true } }
        };

        var result = await ControllerFor(Roles.Admin).SaveAttendance(5, request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Enroll_Twice_ReturnsConflict()
    {
        _repository.Setup(r => r.EnrollAsync(5, 1)).ThrowsAsync(new DuplicateRecordException());

        var result = await ControllerFor(Roles.Admin).Enroll(5, new EnrollRequest { StudentId = 1 });

        Assert.IsType<ConflictObjectResult>(result);
    }
}
