using CourseApp.Api.Models;

namespace CourseApp.Api.Data;

public interface ICourseRepository
{
    Task<List<Course>> GetAllAsync();
    Task<Course?> GetByIdAsync(int id);
    Task<int> CreateAsync(Course course);
    Task<bool> UpdateAsync(Course course);
    Task<bool> DeleteAsync(int id);
}

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<int> CreateAsync(User user);
    Task<List<UserSummary>> GetAllAsync();
    Task<bool> UpdateAsync(User user);
    Task<bool> DeleteAsync(int id);
}

/// <summary>Thrown when a record cannot be deleted because other records point to it.</summary>
public class RecordInUseException : Exception
{
    public RecordInUseException(Exception? inner = null) : base("Record is in use.", inner) { }
}

/// <summary>Thrown when a unique value (course code, email) already exists.</summary>
public class DuplicateRecordException : Exception
{
    public DuplicateRecordException(Exception? inner = null) : base("Record already exists.", inner) { }
}
