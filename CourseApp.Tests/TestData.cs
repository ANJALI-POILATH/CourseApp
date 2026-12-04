using System.Runtime.CompilerServices;
using CourseApp.Api.Models;
using Microsoft.Data.SqlClient;

namespace CourseApp.Tests;

internal static class TestData
{
    // SqlException has no public constructor, so create an empty instance to throw from mocks.
    public static SqlException SqlError() =>
        (SqlException)RuntimeHelpers.GetUninitializedObject(typeof(SqlException));

    public static CourseRequest ValidRequest() => new()
    {
        CourseCode = " CS101 ",
        Title = "Programming",
        Description = "Basics",
        Credits = 4
    };
}
