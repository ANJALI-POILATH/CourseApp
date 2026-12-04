using System.Data;
using CourseApp.Api.Models;
using Microsoft.Data.SqlClient;

namespace CourseApp.Api.Data;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            SELECT UserId, Name, DateOfBirth, Designation, Email, PasswordHash
            FROM dbo.Users WHERE Email = @Email", connection);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new User
        {
            UserId = reader.GetInt32(0),
            Name = reader.GetString(1),
            DateOfBirth = reader.GetDateTime(2),
            Designation = reader.GetString(3),
            Email = reader.GetString(4),
            PasswordHash = reader.GetString(5)
        };
    }

    // Admin accounts are excluded here and in update/delete, so they cannot be changed through the API.
    public async Task<List<UserSummary>> GetAllAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            SELECT UserId, Name, DateOfBirth, Designation, Email
            FROM dbo.Users WHERE Designation <> 'Admin'
            ORDER BY Designation DESC, Name", connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        var users = new List<UserSummary>();
        while (await reader.ReadAsync())
        {
            users.Add(new UserSummary(reader.GetInt32(0), reader.GetString(1), reader.GetDateTime(2),
                reader.GetString(3), reader.GetString(4)));
        }
        return users;
    }

    public async Task<bool> UpdateAsync(User user)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            UPDATE dbo.Users SET Name = @Name, DateOfBirth = @DateOfBirth, Email = @Email
            WHERE UserId = @UserId AND Designation <> 'Admin'", connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = user.Name;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = user.DateOfBirth;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = user.Email;
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;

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
        await using var command = new SqlCommand(
            "DELETE FROM dbo.Users WHERE UserId = @UserId AND Designation <> 'Admin'", connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        try
        {
            return await command.ExecuteNonQueryAsync() > 0;
        }
        catch (SqlException ex) when (ex.Number == 547) // foreign key: the teacher still has courses
        {
            throw new RecordInUseException(ex);
        }
    }

    public async Task<int> CreateAsync(User user)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(@"
            INSERT INTO dbo.Users (Name, DateOfBirth, Designation, Email, PasswordHash)
            OUTPUT INSERTED.UserId
            VALUES (@Name, @DateOfBirth, @Designation, @Email, @PasswordHash)", connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = user.Name;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = user.DateOfBirth;
        command.Parameters.Add("@Designation", SqlDbType.NVarChar, 10).Value = user.Designation;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = user.Email;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = user.PasswordHash;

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
}
