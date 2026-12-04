using System.ComponentModel.DataAnnotations;

namespace CourseApp.Api.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string TeacherOrAdmin = Teacher + "," + Admin;
    public const string Teacher = "Teacher";
    public const string Student = "Student";
}

public class User
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string Designation { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public class Course
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public int Credits { get; set; }
    public int CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public int? TeacherId { get; set; }
    public string? TeacherName { get; set; }
}

/// <summary>What a client may send. Server-owned fields (id, creator) are deliberately absent.</summary>
public class CourseRequest
{
    [Required, StringLength(20)]
    public string CourseCode { get; set; } = "";

    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 10)]
    public int Credits { get; set; }
}

public class RegisterRequest
{
    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [Required]
    public DateTime? DateOfBirth { get; set; }

    [Required, RegularExpression("^(Teacher|Student)$", ErrorMessage = "Designation must be Teacher or Student.")]
    public string Designation { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
}

/// <summary>Admin edit of an account. Role and password are deliberately not editable.</summary>
public class UpdateUserRequest
{
    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [Required]
    public DateTime? DateOfBirth { get; set; }

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
}

public record UserSummary(int UserId, string Name, DateTime DateOfBirth, string Designation, string Email);

public static class DateRules
{
    public static bool IsValidDateOfBirth(DateTime date) => date.Date < DateTime.Today && date.Year >= 1900;
}

public class LoginRequest
{
    [Required]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public record LoginResponse(string Token, string Name, string Role);
