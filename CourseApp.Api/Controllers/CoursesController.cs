using System.Security.Claims;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ICourseRepository _repository;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(ICourseRepository repository, ILogger<CoursesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // API 1 - Read (Student and Teacher)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            return Ok(await _repository.GetAllAsync());
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    // API 2 - Create (Teacher)
    [HttpPost]
    [Authorize(Roles = Roles.TeacherOrAdmin)]
    public async Task<IActionResult> Create(CourseRequest? request)
    {
        if (request is null) return BadRequest(new { message = "Course details are required." });
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();

        var course = ToCourse(request);
        course.CreatedBy = userId;
        course.CreatedByName = User.FindFirstValue(ClaimTypes.Name);

        try
        {
            course.CourseId = await _repository.CreateAsync(course);
            return Created($"/api/courses/{course.CourseId}", course);
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "A course with this code already exists." });
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    // API 3 - Update (Teacher)
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.TeacherOrAdmin)]
    public async Task<IActionResult> Update(int id, CourseRequest? request)
    {
        if (id <= 0 || request is null) return BadRequest(new { message = "A valid id and course details are required." });

        var course = ToCourse(request);
        course.CourseId = id;

        try
        {
            if (!await _repository.UpdateAsync(course)) return NotFound(new { message = "Course not found." });
            return Ok(await _repository.GetByIdAsync(id));
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "A course with this code already exists." });
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    // API 4 - Delete (Teacher)
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.TeacherOrAdmin)]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return BadRequest(new { message = "A valid id is required." });

        try
        {
            if (!await _repository.DeleteAsync(id)) return NotFound(new { message = "Course not found." });
            return NoContent();
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    private static Course ToCourse(CourseRequest request) => new()
    {
        CourseCode = request.CourseCode.Trim(),
        Title = request.Title.Trim(),
        Description = request.Description?.Trim(),
        Credits = request.Credits
    };

    private ObjectResult DatabaseError(SqlException ex)
    {
        _logger.LogError(ex, "Database operation failed.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "A database error occurred." });
    }
}
