using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Controllers;

/// <summary>Admin management of teacher and student accounts.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserRepository users, IPasswordHasher<User> hasher, ILogger<UsersController> logger)
    {
        _users = users;
        _hasher = hasher;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            return Ok(await _users.GetAllAsync());
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(RegisterRequest request)
    {
        if (!DateRules.IsValidDateOfBirth(request.DateOfBirth!.Value))
            return BadRequest(new { message = "Enter a valid date of birth." });

        var user = new User
        {
            Name = request.Name.Trim(),
            DateOfBirth = request.DateOfBirth.Value.Date,
            Designation = request.Designation,
            Email = request.Email.Trim().ToLowerInvariant()
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        try
        {
            await _users.CreateAsync(user);
            return StatusCode(StatusCodes.Status201Created, new { message = "Account created." });
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateUserRequest request)
    {
        if (id <= 0 || !DateRules.IsValidDateOfBirth(request.DateOfBirth!.Value))
            return BadRequest(new { message = "A valid id and date of birth are required." });

        var user = new User
        {
            UserId = id,
            Name = request.Name.Trim(),
            DateOfBirth = request.DateOfBirth.Value.Date,
            Email = request.Email.Trim().ToLowerInvariant()
        };

        try
        {
            if (!await _users.UpdateAsync(user)) return NotFound(new { message = "User not found." });
            return NoContent();
        }
        catch (DuplicateRecordException)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return BadRequest(new { message = "A valid id is required." });

        try
        {
            if (!await _users.DeleteAsync(id)) return NotFound(new { message = "User not found." });
            return NoContent();
        }
        catch (RecordInUseException)
        {
            return Conflict(new { message = "This teacher still has courses or notices. Reassign or delete those first." });
        }
        catch (SqlException ex)
        {
            return DatabaseError(ex);
        }
    }

    private ObjectResult DatabaseError(SqlException ex)
    {
        _logger.LogError(ex, "Database operation failed.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "A database error occurred." });
    }
}
