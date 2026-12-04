using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CourseApp.Api.Data;
using CourseApp.Api.Models;
using CourseApp.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CourseApp.Tests;

/// <summary>
/// Runs the real pipeline in memory (JWT + [Authorize]) with a mocked data layer.
/// Calling a controller method directly would skip authorization, so it is tested here.
/// </summary>
public class RoleAccessTests : IDisposable
{
    private readonly Mock<ICourseRepository> _repository = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly WebApplicationFactory<Program> _factory;

    public RoleAccessTests()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Course>());
        _repository.Setup(r => r.CreateAsync(It.IsAny<Course>())).ReturnsAsync(1);
        _repository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        _users.Setup(u => u.GetAllAsync()).ReturnsAsync(new List<UserSummary>());

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Key", "unit-test-signing-key-that-is-long-enough-123");
            builder.UseSetting("Admin:Email", ""); // no admin seeding against a real database
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped(_ => _repository.Object);
                services.AddScoped(_ => _users.Object);
            });
        });
    }

    public void Dispose() => _factory.Dispose();

    private HttpClient ClientFor(string? role)
    {
        var client = _factory.CreateClient();
        if (role is not null)
        {
            var tokens = _factory.Services.GetRequiredService<ITokenService>();
            var token = tokens.CreateToken(new User { UserId = 1, Name = "Test", Designation = role });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return client;
    }

    private static CourseRequest Body() => new() { CourseCode = "CS101", Title = "Programming", Credits = 4 };

    [Fact]
    public async Task NoToken_CannotReadCourses()
    {
        var response = await ClientFor(null).GetAsync("/api/courses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Student_CanRead()
    {
        var response = await ClientFor(Roles.Student).GetAsync("/api/courses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/courses")]
    [InlineData("PUT", "/api/courses/1")]
    [InlineData("DELETE", "/api/courses/1")]
    public async Task Student_CannotChangeCourses(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(Body()) };

        var response = await ClientFor(Roles.Student).SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_CanCreateAndDelete()
    {
        var client = ClientFor(Roles.Teacher);

        var created = await client.PostAsJsonAsync("/api/courses", Body());
        var deleted = await client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Theory]
    [InlineData("Admin", HttpStatusCode.OK)]
    [InlineData("Teacher", HttpStatusCode.Forbidden)]
    [InlineData("Student", HttpStatusCode.Forbidden)]
    public async Task OnlyAdmin_CanManageUsers(string role, HttpStatusCode expected)
    {
        var response = await ClientFor(role).GetAsync("/api/users");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task PublicRegistration_CannotCreateAdmin()
    {
        var response = await ClientFor(null).PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "x", DateOfBirth = new DateTime(2000, 1, 1), Designation = Roles.Admin,
            Email = "x@example.com", Password = "Secret123!"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _users.Verify(u => u.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Teacher_InvalidCredits_ReturnsBadRequest()
    {
        var body = Body();
        body.Credits = 0;

        var response = await ClientFor(Roles.Teacher).PostAsJsonAsync("/api/courses", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
