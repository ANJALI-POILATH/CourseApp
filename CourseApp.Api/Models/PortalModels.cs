using System.ComponentModel.DataAnnotations;

namespace CourseApp.Api.Models;

public record SchoolClass(int ClassId, string Name, int StudentCount);
public record ClassStudent(int UserId, string Name, int? ClassId);
public record Person(int UserId, string Name);
public record CourseRoster(List<Person> Enrolled, List<Person> Available);
public record AttendanceRow(int StudentId, string Name, bool? IsPresent);
public record MarkRow(int StudentId, string Name, decimal? Score, decimal? MaxScore);
public record CourseResult(string CourseCode, string Title, int DaysPresent, int DaysTotal, List<ExamResult> Marks);
public record ExamResult(string ExamName, decimal Score, decimal MaxScore);
public record StudentReport(string? ClassName, List<CourseResult> Courses);
public record Notice(int NoticeId, string Title, string Body, int PostedBy, string PostedByName, DateTime PostedAt);
public record DashboardSummary(int Students, int Teachers, int Courses, int Classes, int Notices);

public class ClassRequest
{
    [Required, StringLength(50)]
    public string Name { get; set; } = "";
}

public class AssignClassRequest
{
    public int? ClassId { get; set; }
}

public class AssignTeacherRequest
{
    public int? TeacherId { get; set; }
}

public class EnrollRequest
{
    [Range(1, int.MaxValue)]
    public int StudentId { get; set; }
}

public class AttendanceEntry
{
    public int StudentId { get; set; }
    public bool IsPresent { get; set; }
}

public class AttendanceRequest
{
    [Required]
    public DateTime? Date { get; set; }

    [Required, MinLength(1)]
    public List<AttendanceEntry> Entries { get; set; } = new();
}

public class MarkEntry
{
    public int StudentId { get; set; }
    public decimal Score { get; set; }
}

public class MarksRequest
{
    [Required, StringLength(50)]
    public string ExamName { get; set; } = "";

    [Range(1, 1000)]
    public decimal MaxScore { get; set; }

    [Required, MinLength(1)]
    public List<MarkEntry> Entries { get; set; } = new();
}

public class NoticeRequest
{
    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Required, StringLength(2000)]
    public string Body { get; set; } = "";
}
