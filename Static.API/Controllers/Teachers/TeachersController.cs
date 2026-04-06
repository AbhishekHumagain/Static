using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Filter;
using Static.Helper.Constants.EnumCollections;
using Static.Infrastructure.Configurations;

namespace Static.API.Controllers.Teachers;

/// <summary>
/// Teacher management endpoints.
/// - SchoolLeader / SuperAdmin can view and manage teachers.
/// - A teacher can view their own profile.
/// JWT must be issued by Keycloak (scheme: "Keycloak").
/// </summary>
[Authorize(AuthenticationSchemes = KeycloakAuthConfiguration.Scheme)]
[ApiController]
[Route("api/teachers")]
public sealed class TeachersController : ControllerBase
{
    /// <summary>
    /// List all teachers.
    /// Accessible by: SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpGet]
    [PermissionRole("read:teachers", StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult GetAll()
    {
        // TODO: wire to MediatR query
        var teachers = new[]
        {
            new { Id = Guid.NewGuid(), Name = "Dr. Maria Santos", Subject = "Mathematics" },
            new { Id = Guid.NewGuid(), Name = "Mr. James Lee",    Subject = "Physics"      }
        };

        return Ok(new { data = teachers, total = teachers.Length });
    }

    /// <summary>
    /// Get a single teacher by id.
    /// Accessible by: SchoolLeader, SuperAdmin, and the Teacher themselves.
    /// </summary>
    [HttpGet("{id:guid}")]
    [PermissionRole("read:teacher", StaticRole.SchoolLeader, StaticRole.SuperAdmin, StaticRole.Teacher)]
    public IActionResult GetById(Guid id)
    {
        // TODO: wire to MediatR query
        return Ok(new { Id = id, Name = "Dr. Maria Santos", Subject = "Mathematics", Email = "maria@school.edu" });
    }

    /// <summary>
    /// Create a teacher profile (Keycloak user already created via Static.Keycloak → POST /users/teachers).
    /// Accessible by: SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpPost]
    [PermissionRole("create:teacher", StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult Create([FromBody] CreateTeacherRequest request)
    {
        // TODO: wire to MediatR command
        var id = Guid.NewGuid();
        return CreatedAtAction(nameof(GetById), new { id }, new { id, request.KeycloakUserId, request.Subject });
    }

    /// <summary>
    /// Update a teacher's profile.
    /// Accessible by: SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpPut("{id:guid}")]
    [PermissionRole("update:teacher", StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult Update(Guid id, [FromBody] UpdateTeacherRequest request)
    {
        // TODO: wire to MediatR command
        return Ok(new { id, updated = true });
    }

    /// <summary>
    /// Delete a teacher profile.
    /// Accessible by: SuperAdmin only.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [PermissionRole("delete:teacher", StaticRole.SuperAdmin)]
    public IActionResult Delete(Guid id)
    {
        // TODO: wire to MediatR command
        return NoContent();
    }

    /// <summary>
    /// A teacher can view their own profile.
    /// Accessible by: Teacher (self).
    /// </summary>
    [HttpGet("me")]
    [PermissionRole("read:self", StaticRole.Teacher)]
    public IActionResult Me()
    {
        var username = User.FindFirst("preferred_username")?.Value ?? "unknown";
        var sub = User.FindFirst("sub")?.Value ?? "unknown";
        var roles = User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                               .Select(c => c.Value);

        return Ok(new { keycloakId = sub, username, roles });
    }
}

public record CreateTeacherRequest(string KeycloakUserId, string Subject, string? PhoneNumber);
public record UpdateTeacherRequest(string? Subject, string? PhoneNumber);
