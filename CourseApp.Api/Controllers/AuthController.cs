using CourseApp.Api.Data;
using CourseApp.Api.Models;
using CourseApp.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IUserRepository users, ITokenService tokens, IPasswordHasher<User> hasher, ILogger<AuthController> logger)
    {
        _users = users;
        _tokens = tokens;
        _hasher = hasher;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var dateOfBirth = request.DateOfBirth!.Value.Date;
        // 1753+ keeps obviously wrong years out; the date must also be in the past.
        if (dateOfBirth >= DateTime.Today || dateOfBirth.Year < 1900)
            return BadRequest(new { message = "Enter a valid date of birth." });

        var user = new User
        {
            Name = request.Name.Trim(),
            DateOfBirth = dateOfBirth,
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

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        try
        {
            var user = await _users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant());
            if (user is null ||
                _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            return Ok(new LoginResponse(_tokens.CreateToken(user), user.Name, user.Designation));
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
