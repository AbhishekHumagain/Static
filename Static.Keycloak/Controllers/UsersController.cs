using Microsoft.AspNetCore.Mvc;
using Static.Keycloak.Models;
using Static.Keycloak.Services;

namespace Static.Keycloak.Controllers;

/// <summary>
/// User management — creates students and teachers in Keycloak
/// and assigns them the matching realm role.
///
/// Roles expected in Keycloak realm:  Student | Teacher | SuperAdmin
/// (Create them once in Admin UI → Realm roles → Add role)
/// </summary>
[ApiController]
[Route("users")]
public sealed class UsersController(
    IKeycloakAdminService adminService,
    ILogger<UsersController> logger) : ControllerBase
{
    /// <summary>Register a new student. Assigns the 'Student' realm role.</summary>
    [HttpPost("students")]
    public async Task<IActionResult> RegisterStudent([FromBody] RegisterUserRequest request, CancellationToken ct)
    {
        try
        {
            var userId = await adminService.CreateUserAsync(request, "Student", ct);
            return CreatedAtAction(nameof(RegisterStudent), new { userId }, new { userId, role = "Student" });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Failed to register student '{Username}'", request.Username);
            return Conflict(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Keycloak communication error while registering student");
            return StatusCode(502, new { message = "Identity provider error. Please try again." });
        }
    }

    /// <summary>Register a new teacher. Assigns the 'Teacher' realm role.</summary>
    [HttpPost("teachers")]
    public async Task<IActionResult> RegisterTeacher([FromBody] RegisterUserRequest request, CancellationToken ct)
    {
        try
        {
            var userId = await adminService.CreateUserAsync(request, "Teacher", ct);
            return CreatedAtAction(nameof(RegisterTeacher), new { userId }, new { userId, role = "Teacher" });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Failed to register teacher '{Username}'", request.Username);
            return Conflict(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Keycloak communication error while registering teacher");
            return StatusCode(502, new { message = "Identity provider error. Please try again." });
        }
    }

    /// <summary>List all users in the realm (admin use).</summary>
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken ct)
    {
        try
        {
            var users = await adminService.GetUsersAsync(ct);
            return Ok(users);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to retrieve users from Keycloak");
            return StatusCode(502, new { message = "Identity provider error." });
        }
    }

    /// <summary>Delete a user by Keycloak user id.</summary>
    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken ct)
    {
        try
        {
            await adminService.DeleteUserAsync(userId, ct);
            return NoContent();
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to delete user '{UserId}'", userId);
            return StatusCode(502, new { message = "Identity provider error." });
        }
    }
}
