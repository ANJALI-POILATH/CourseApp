using System.Data;
using CourseApp.Api.Models;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Data;

public interface ISchoolRepository
{
    Task<DashboardSummary> GetSummaryAsync();
    Task<List<SchoolClass>> GetClassesAsync();
    Task<List<ClassStudent>> GetClassStudentsAsync();
    Task CreateClassAsync(string name);
    Task<bool> RenameClassAsync(int id, string name);
    Task<bool> DeleteClassAsync(int id);
    Task<bool> AssignClassAsync(int studentId, int? classId);
    Task<List<Notice>> GetNoticesAsync();
    Task CreateNoticeAsync(string title, string body, int postedBy);
    /// <param name="onlyPostedBy">When set, the notice is deleted only if this user posted it.</param>
    Task<bool> DeleteNoticeAsync(int id, int? onlyPostedBy);
}

public interface ICourseworkRepository
{
    Task<bool> TeachesAsync(int courseId, int teacherId);
    Task<bool> AssignTeacherAsync(int courseId, int? teacherId);
    Task<List<Person>> GetTeachersAsync();
    Task<CourseRoster> GetRosterAsync(int courseId);
    Task<bool> EnrollAsync(int courseId, int studentId);
    Task<bool> UnenrollAsync(int courseId, int studentId);
    Task<List<AttendanceRow>> GetAttendanceAsync(int courseId, DateTime date);
    Task SaveAttendanceAsync(int courseId, DateTime date, IEnumerable<AttendanceEntry> entries);
    Task<List<MarkRow>> GetMarksAsync(int courseId, string examName);
    Task SaveMarksAsync(int courseId, string examName, decimal maxScore, IEnumerable<MarkEntry> entries);
    Task<StudentReport> GetReportAsync(int studentId);
}

/// <summary>Shared ADO.NET plumbing. Values are always passed as parameters, never concatenated.</summary>
public abstract class SqlRepository
{
    private readonly string _connectionString;

    protected SqlRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    protected async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }

    protected static SqlCommand Command(SqlConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    protected async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<T>();
        while (await reader.ReadAsync()) rows.Add(map(reader));
        return rows;
    }

    protected async Task<int> ExecuteAsync(string sql, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        try
        {
            return await command.ExecuteNonQueryAsync();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new DuplicateRecordException(ex);
        }
    }
}

public class SchoolRepository : SqlRepository, ISchoolRepository
{
    public SchoolRepository(IConfiguration configuration) : base(configuration) { }

    public async Task<DashboardSummary> GetSummaryAsync() => (await QueryAsync(@"
        SELECT (SELECT COUNT(*) FROM dbo.Users WHERE Designation = 'Student'),
               (SELECT COUNT(*) FROM dbo.Users WHERE Designation = 'Teacher'),
               (SELECT COUNT(*) FROM dbo.Courses),
               (SELECT COUNT(*) FROM dbo.Classes),
               (SELECT COUNT(*) FROM dbo.Notices)",
        r => new DashboardSummary(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4))))[0];

    public Task<List<SchoolClass>> GetClassesAsync() => QueryAsync(@"
        SELECT c.ClassId, c.Name, COUNT(u.UserId)
        FROM dbo.Classes c
        LEFT JOIN dbo.Users u ON u.ClassId = c.ClassId
        GROUP BY c.ClassId, c.Name
        ORDER BY c.Name",
        r => new SchoolClass(r.GetInt32(0), r.GetString(1), r.GetInt32(2)));

    public Task<List<ClassStudent>> GetClassStudentsAsync() => QueryAsync(
        "SELECT UserId, Name, ClassId FROM dbo.Users WHERE Designation = 'Student' ORDER BY Name",
        r => new ClassStudent(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2)));

    public Task CreateClassAsync(string name) =>
        ExecuteAsync("INSERT INTO dbo.Classes (Name) VALUES (@Name)", ("@Name", name));

    public async Task<bool> RenameClassAsync(int id, string name) =>
        await ExecuteAsync("UPDATE dbo.Classes SET Name = @Name WHERE ClassId = @Id", ("@Name", name), ("@Id", id)) > 0;

    public async Task<bool> DeleteClassAsync(int id) =>
        await ExecuteAsync("DELETE FROM dbo.Classes WHERE ClassId = @Id", ("@Id", id)) > 0;

    public async Task<bool> AssignClassAsync(int studentId, int? classId) => await ExecuteAsync(@"
        UPDATE dbo.Users SET ClassId = @ClassId
        WHERE UserId = @StudentId AND Designation = 'Student'
          AND (@ClassId IS NULL OR EXISTS (SELECT 1 FROM dbo.Classes WHERE ClassId = @ClassId))",
        ("@ClassId", classId), ("@StudentId", studentId)) > 0;

    public Task<List<Notice>> GetNoticesAsync() => QueryAsync(@"
        SELECT n.NoticeId, n.Title, n.Body, n.PostedBy, u.Name, n.PostedAt
        FROM dbo.Notices n
        INNER JOIN dbo.Users u ON u.UserId = n.PostedBy
        ORDER BY n.PostedAt DESC",
        r => new Notice(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetString(4),
            DateTime.SpecifyKind(r.GetDateTime(5), DateTimeKind.Utc)));

    public Task CreateNoticeAsync(string title, string body, int postedBy) => ExecuteAsync(
        "INSERT INTO dbo.Notices (Title, Body, PostedBy) VALUES (@Title, @Body, @PostedBy)",
        ("@Title", title), ("@Body", body), ("@PostedBy", postedBy));

    public async Task<bool> DeleteNoticeAsync(int id, int? onlyPostedBy) => await ExecuteAsync(
        "DELETE FROM dbo.Notices WHERE NoticeId = @Id AND (@PostedBy IS NULL OR PostedBy = @PostedBy)",
        ("@Id", id), ("@PostedBy", onlyPostedBy)) > 0;
}

public class CourseworkRepository : SqlRepository, ICourseworkRepository
{
    public CourseworkRepository(IConfiguration configuration) : base(configuration) { }

    public async Task<bool> TeachesAsync(int courseId, int teacherId) => (await QueryAsync(
        "SELECT 1 FROM dbo.Courses WHERE CourseId = @CourseId AND TeacherId = @TeacherId",
        _ => true, ("@CourseId", courseId), ("@TeacherId", teacherId))).Count > 0;

    public async Task<bool> AssignTeacherAsync(int courseId, int? teacherId) => await ExecuteAsync(@"
        UPDATE dbo.Courses SET TeacherId = @TeacherId
        WHERE CourseId = @CourseId
          AND (@TeacherId IS NULL OR EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @TeacherId AND Designation = 'Teacher'))",
        ("@TeacherId", teacherId), ("@CourseId", courseId)) > 0;

    public Task<List<Person>> GetTeachersAsync() => QueryAsync(
        "SELECT UserId, Name FROM dbo.Users WHERE Designation = 'Teacher' ORDER BY Name",
        r => new Person(r.GetInt32(0), r.GetString(1)));

    public async Task<CourseRoster> GetRosterAsync(int courseId)
    {
        var students = await QueryAsync(@"
            SELECT u.UserId, u.Name, CASE WHEN e.EnrollmentId IS NULL THEN 0 ELSE 1 END
            FROM dbo.Users u
            LEFT JOIN dbo.Enrollments e ON e.StudentId = u.UserId AND e.CourseId = @CourseId
            WHERE u.Designation = 'Student'
            ORDER BY u.Name",
            r => (Person: new Person(r.GetInt32(0), r.GetString(1)), Enrolled: r.GetInt32(2) == 1),
            ("@CourseId", courseId));

        return new CourseRoster(
            students.Where(s => s.Enrolled).Select(s => s.Person).ToList(),
            students.Where(s => !s.Enrolled).Select(s => s.Person).ToList());
    }

    public async Task<bool> EnrollAsync(int courseId, int studentId) => await ExecuteAsync(@"
        INSERT INTO dbo.Enrollments (StudentId, CourseId)
        SELECT u.UserId, c.CourseId
        FROM dbo.Users u CROSS JOIN dbo.Courses c
        WHERE u.UserId = @StudentId AND u.Designation = 'Student' AND c.CourseId = @CourseId",
        ("@StudentId", studentId), ("@CourseId", courseId)) > 0;

    public async Task<bool> UnenrollAsync(int courseId, int studentId) => await ExecuteAsync(
        "DELETE FROM dbo.Enrollments WHERE CourseId = @CourseId AND StudentId = @StudentId",
        ("@CourseId", courseId), ("@StudentId", studentId)) > 0;

    public Task<List<AttendanceRow>> GetAttendanceAsync(int courseId, DateTime date) => QueryAsync(@"
        SELECT u.UserId, u.Name, a.IsPresent
        FROM dbo.Enrollments e
        INNER JOIN dbo.Users u ON u.UserId = e.StudentId
        LEFT JOIN dbo.Attendance a ON a.EnrollmentId = e.EnrollmentId AND a.AttendanceDate = @Date
        WHERE e.CourseId = @CourseId
        ORDER BY u.Name",
        r => new AttendanceRow(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetBoolean(2)),
        ("@CourseId", courseId), ("@Date", date.Date));

    // All rows are saved together or not at all. Joining Enrollments ignores students not in this course.
    public Task SaveAttendanceAsync(int courseId, DateTime date, IEnumerable<AttendanceEntry> entries) =>
        SaveAllAsync(@"
            UPDATE a SET IsPresent = @IsPresent
            FROM dbo.Attendance a INNER JOIN dbo.Enrollments e ON e.EnrollmentId = a.EnrollmentId
            WHERE e.CourseId = @CourseId AND e.StudentId = @StudentId AND a.AttendanceDate = @Date;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.Attendance (EnrollmentId, AttendanceDate, IsPresent)
                SELECT EnrollmentId, @Date, @IsPresent FROM dbo.Enrollments
                WHERE CourseId = @CourseId AND StudentId = @StudentId;",
            entries.Select(e => new (string, object?)[]
            {
                ("@CourseId", courseId), ("@StudentId", e.StudentId), ("@Date", date.Date), ("@IsPresent", e.IsPresent)
            }));

    public Task<List<MarkRow>> GetMarksAsync(int courseId, string examName) => QueryAsync(@"
        SELECT u.UserId, u.Name, m.Score, m.MaxScore
        FROM dbo.Enrollments e
        INNER JOIN dbo.Users u ON u.UserId = e.StudentId
        LEFT JOIN dbo.Marks m ON m.EnrollmentId = e.EnrollmentId AND m.ExamName = @ExamName
        WHERE e.CourseId = @CourseId
        ORDER BY u.Name",
        r => new MarkRow(r.GetInt32(0), r.GetString(1),
            r.IsDBNull(2) ? null : r.GetDecimal(2), r.IsDBNull(3) ? null : r.GetDecimal(3)),
        ("@CourseId", courseId), ("@ExamName", examName));

    public Task SaveMarksAsync(int courseId, string examName, decimal maxScore, IEnumerable<MarkEntry> entries) =>
        SaveAllAsync(@"
            UPDATE m SET Score = @Score, MaxScore = @MaxScore
            FROM dbo.Marks m INNER JOIN dbo.Enrollments e ON e.EnrollmentId = m.EnrollmentId
            WHERE e.CourseId = @CourseId AND e.StudentId = @StudentId AND m.ExamName = @ExamName;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.Marks (EnrollmentId, ExamName, Score, MaxScore)
                SELECT EnrollmentId, @ExamName, @Score, @MaxScore FROM dbo.Enrollments
                WHERE CourseId = @CourseId AND StudentId = @StudentId;",
            entries.Select(e => new (string, object?)[]
            {
                ("@CourseId", courseId), ("@StudentId", e.StudentId), ("@ExamName", examName),
                ("@Score", e.Score), ("@MaxScore", maxScore)
            }));

    public async Task<StudentReport> GetReportAsync(int studentId)
    {
        var className = (await QueryAsync(@"
            SELECT c.Name FROM dbo.Users u INNER JOIN dbo.Classes c ON c.ClassId = u.ClassId
            WHERE u.UserId = @Id", r => r.GetString(0), ("@Id", studentId))).FirstOrDefault();

        var courses = await QueryAsync(@"
            SELECT e.EnrollmentId, c.CourseCode, c.Title,
                   (SELECT COUNT(*) FROM dbo.Attendance a WHERE a.EnrollmentId = e.EnrollmentId AND a.IsPresent = 1),
                   (SELECT COUNT(*) FROM dbo.Attendance a WHERE a.EnrollmentId = e.EnrollmentId)
            FROM dbo.Enrollments e
            INNER JOIN dbo.Courses c ON c.CourseId = e.CourseId
            WHERE e.StudentId = @Id
            ORDER BY c.CourseCode",
            r => (Id: r.GetInt32(0), Result: new CourseResult(r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4), new())),
            ("@Id", studentId));

        var marks = await QueryAsync(@"
            SELECT m.EnrollmentId, m.ExamName, m.Score, m.MaxScore
            FROM dbo.Marks m
            INNER JOIN dbo.Enrollments e ON e.EnrollmentId = m.EnrollmentId
            WHERE e.StudentId = @Id
            ORDER BY m.ExamName",
            r => (Id: r.GetInt32(0), Exam: new ExamResult(r.GetString(1), r.GetDecimal(2), r.GetDecimal(3))),
            ("@Id", studentId));

        foreach (var (id, result) in courses)
            result.Marks.AddRange(marks.Where(m => m.Id == id).Select(m => m.Exam));

        return new StudentReport(className, courses.Select(c => c.Result).ToList());
    }

    private async Task SaveAllAsync(string sql, IEnumerable<(string, object?)[]> rows)
    {
        await using var connection = await OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        foreach (var parameters in rows)
        {
            await using var command = Command(connection, sql, parameters);
            command.Transaction = transaction;
            await command.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }
}
