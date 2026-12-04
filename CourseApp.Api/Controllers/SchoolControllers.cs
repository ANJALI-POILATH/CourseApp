using System.Security.Claims;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Controllers;

/// <summary>Turns any database failure into the same safe response.</summary>
public class DatabaseErrorFilter : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        if (context.Exception is not SqlException) return;
        context.HttpContext.RequestServices.GetRequiredService<ILogger<DatabaseErrorFilter>>()
            .LogError(context.Exception, "Database operation failed.");
        context.Result = new ObjectResult(new { message = "A database error occurred." }) { StatusCode = 500 };
        context.ExceptionHandled = true;
    }
}

/// <summary>Base class for the portal controllers (inheritance keeps the shared rules in one place).</summary>
[ApiController]
[Authorize]
[DatabaseErrorFilter]
public abstract class PortalController : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected ObjectResult NotFoundMessage(string message) => NotFound(new { message });
}

[Route("api/dashboard")]
public class DashboardController : PortalController
{
    private readonly ISchoolRepository _school;
    public DashboardController(ISchoolRepository school) => _school = school;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _school.GetSummaryAsync());
}

[Route("api/classes")]
[Authorize(Roles = Roles.Admin)]
public class ClassesController : PortalController
{
    private readonly ISchoolRepository _school;
    public ClassesController(ISchoolRepository school) => _school = school;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(new
    {
        classes = await _school.GetClassesAsync(),
        students = await _school.GetClassStudentsAsync()
    });

    [HttpPost]
    public async Task<IActionResult> Create(ClassRequest request)
    {
        try
        {
            await _school.CreateClassAsync(request.Name.Trim());
            return StatusCode(StatusCodes.Status201Created);
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "A class with this name already exists." });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, ClassRequest request)
    {
        try
        {
            return await _school.RenameClassAsync(id, request.Name.Trim()) ? NoContent() : NotFoundMessage("Class not found.");
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "A class with this name already exists." });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await _school.DeleteClassAsync(id) ? NoContent() : NotFoundMessage("Class not found.");

    [HttpPut("students/{studentId:int}")]
    public async Task<IActionResult> Assign(int studentId, AssignClassRequest request) =>
        await _school.AssignClassAsync(studentId, request.ClassId) ? NoContent() : NotFoundMessage("Student or class not found.");
}

[Route("api/notices")]
public class NoticesController : PortalController
{
    private readonly ISchoolRepository _school;
    public NoticesController(ISchoolRepository school) => _school = school;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _school.GetNoticesAsync());

    [HttpPost]
    [Authorize(Roles = Roles.TeacherOrAdmin)]
    public async Task<IActionResult> Create(NoticeRequest request)
    {
        await _school.CreateNoticeAsync(request.Title.Trim(), request.Body.Trim(), CurrentUserId);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.TeacherOrAdmin)]
    public async Task<IActionResult> Delete(int id)
    {
        int? owner = User.IsInRole(Roles.Admin) ? null : CurrentUserId;
        return await _school.DeleteNoticeAsync(id, owner) ? NoContent() : NotFoundMessage("Notice not found, or it is not yours.");
    }
}

/// <summary>Enrollment, attendance and marks. A teacher may only touch courses assigned to them.</summary>
[Route("api/courses/{courseId:int}")]
[Authorize(Roles = Roles.TeacherOrAdmin)]
public class CourseworkController : PortalController
{
    private readonly ICourseworkRepository _coursework;
    public CourseworkController(ICourseworkRepository coursework) => _coursework = coursework;

    private async Task<bool> CanManageAsync(int courseId) =>
        User.IsInRole(Roles.Admin) || await _coursework.TeachesAsync(courseId, CurrentUserId);

    [HttpGet("students")]
    public async Task<IActionResult> GetRoster(int courseId) =>
        await CanManageAsync(courseId) ? Ok(await _coursework.GetRosterAsync(courseId)) : Forbid();

    [HttpPost("students")]
    public async Task<IActionResult> Enroll(int courseId, EnrollRequest request)
    {
        if (!await CanManageAsync(courseId)) return Forbid();
        try
        {
            return await _coursework.EnrollAsync(courseId, request.StudentId)
                ? StatusCode(StatusCodes.Status201Created)
                : NotFoundMessage("Student or course not found.");
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "This student is already enrolled." });
        }
    }

    [HttpDelete("students/{studentId:int}")]
    public async Task<IActionResult> Unenroll(int courseId, int studentId)
    {
        if (!await CanManageAsync(courseId)) return Forbid();
        return await _coursework.UnenrollAsync(courseId, studentId) ? NoContent() : NotFoundMessage("Enrollment not found.");
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendance(int courseId, [FromQuery] DateTime date) =>
        await CanManageAsync(courseId) ? Ok(await _coursework.GetAttendanceAsync(courseId, date)) : Forbid();

    [HttpPut("attendance")]
    public async Task<IActionResult> SaveAttendance(int courseId, AttendanceRequest request)
    {
        if (!await CanManageAsync(courseId)) return Forbid();
        var date = request.Date!.Value.Date;
        if (date > DateTime.Today || date.Year < 2000)
            return BadRequest(new { message = "Choose a date that is not in the future." });

        await _coursework.SaveAttendanceAsync(courseId, date, request.Entries);
        return NoContent();
    }

    [HttpGet("marks")]
    public async Task<IActionResult> GetMarks(int courseId, [FromQuery] string exam) =>
        await CanManageAsync(courseId) ? Ok(await _coursework.GetMarksAsync(courseId, exam.Trim())) : Forbid();

    [HttpPut("marks")]
    public async Task<IActionResult> SaveMarks(int courseId, MarksRequest request)
    {
        if (!await CanManageAsync(courseId)) return Forbid();
        if (request.Entries.Any(e => e.Score < 0 || e.Score > request.MaxScore))
            return BadRequest(new { message = "Each score must be between 0 and the maximum." });

        await _coursework.SaveMarksAsync(courseId, request.ExamName.Trim(), request.MaxScore, request.Entries);
        return NoContent();
    }

    [HttpPut("teacher")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> AssignTeacher(int courseId, AssignTeacherRequest request) =>
        await _coursework.AssignTeacherAsync(courseId, request.TeacherId) ? NoContent() : NotFoundMessage("Course or teacher not found.");

    [HttpGet("/api/teachers")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> GetTeachers() => Ok(await _coursework.GetTeachersAsync());
}

[Route("api/me")]
[Authorize(Roles = Roles.Student)]
public class MyReportController : PortalController
{
    private readonly ICourseworkRepository _coursework;
    public MyReportController(ICourseworkRepository coursework) => _coursework = coursework;

    // The student id comes from the token, so one student can never ask for another's report.
    [HttpGet("report")]
    public async Task<IActionResult> Get() => Ok(await _coursework.GetReportAsync(CurrentUserId));
}
