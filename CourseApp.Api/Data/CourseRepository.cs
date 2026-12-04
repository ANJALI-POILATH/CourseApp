using System.Data;
using CourseApp.Api.Models;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Data;

public class CourseRepository : ICourseRepository
{
    private const string SelectSql = @"
        SELECT c.CourseId, c.CourseCode, c.Title, c.Description, c.Credits, c.CreatedBy, u.Name AS CreatedByName,
               c.TeacherId, t.Name AS TeacherName
        FROM dbo.Courses c
        INNER JOIN dbo.Users u ON u.UserId = c.CreatedBy
        LEFT JOIN dbo.Users t ON t.UserId = c.TeacherId";

    private readonly string _connectionString;

    public CourseRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    // Disconnected access: SqlDataAdapter opens the connection, fills the DataTable and closes it.
    public Task<List<Course>> GetAllAsync()
    {
        using var connection = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(SelectSql + " ORDER BY c.CourseCode", connection);
        var table = new DataTable();
        adapter.Fill(table);

        var courses = table.Rows.Cast<DataRow>().Select(row => new Course
        {
            CourseId = (int)row["CourseId"],
            CourseCode = (string)row["CourseCode"],
            Title = (string)row["Title"],
            Description = row["Description"] as string,
            Credits = (int)row["Credits"],
            CreatedBy = (int)row["CreatedBy"],
            CreatedByName = (string)row["CreatedByName"],
            TeacherId = row["TeacherId"] as int?,
            TeacherName = row["TeacherName"] as string
        }).ToList();

        return Task.FromResult(courses);
    }

    // Connected access: forward-only, read-only SqlDataReader.
    public async Task<Course?> GetByIdAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(SelectSql + " WHERE c.CourseId = @CourseId", connection);
        command.Parameters.Add("@CourseId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new Course
        {
            CourseId = reader.GetInt32(0),
            CourseCode = reader.GetString(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            Credits = reader.GetInt32(4),
            CreatedBy = reader.GetInt32(5),
            CreatedByName = reader.GetString(6),
            TeacherId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
            TeacherName = reader.IsDBNull(8) ? null : reader.GetString(8)
        };
    }

    public async Task<int> CreateAsync(Course course)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            INSERT INTO dbo.Courses (CourseCode, Title, Description, Credits, CreatedBy, TeacherId)
            OUTPUT INSERTED.CourseId
            VALUES (@CourseCode, @Title, @Description, @Credits, @CreatedBy,
                    (SELECT UserId FROM dbo.Users WHERE UserId = @CreatedBy AND Designation = 'Teacher'))", connection);
        AddCourseParameters(command, course);
        command.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = course.CreatedBy;

        await connection.OpenAsync();
        try
        {
            return (int)(await command.ExecuteScalarAsync())!;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new DuplicateRecordException(ex);
        }
    }

    public async Task<bool> UpdateAsync(Course course)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            UPDATE dbo.Courses
            SET CourseCode = @CourseCode, Title = @Title, Description = @Description, Credits = @Credits
            WHERE CourseId = @CourseId", connection);
        AddCourseParameters(command, course);
        command.Parameters.Add("@CourseId", SqlDbType.Int).Value = course.CourseId;

        await connection.OpenAsync();
        try
        {
            return await command.ExecuteNonQueryAsync() > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new DuplicateRecordException(ex);
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("DELETE FROM dbo.Courses WHERE CourseId = @CourseId", connection);
        command.Parameters.Add("@CourseId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    private static void AddCourseParameters(SqlCommand command, Course course)
    {
        command.Parameters.Add("@CourseCode", SqlDbType.NVarChar, 20).Value = course.CourseCode;
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 150).Value = course.Title;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = (object?)course.Description ?? DBNull.Value;
        command.Parameters.Add("@Credits", SqlDbType.Int).Value = course.Credits;
    }
}
