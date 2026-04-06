using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Filter;
using Static.Helper.Constants.EnumCollections;
using Static.Infrastructure.Configurations;

namespace Static.API.Controllers.Students;

/// <summary>
/// Student management endpoints.
/// - Any authenticated Teacher, SchoolLeader, or SuperAdmin can view students.
/// - Only SuperAdmin / SchoolLeader can update or delete.
/// JWT must be issued by Keycloak (scheme: "Keycloak").
/// </summary>
[Authorize(AuthenticationSchemes = KeycloakAuthConfiguration.Scheme)]
[ApiController]
[Route("api/students")]
public sealed class StudentsController : ControllerBase
{
    /// <summary>
    /// Get all students.
    /// Accessible by: Teacher, SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpGet]
    [PermissionRole("read:students", StaticRole.Teacher, StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult GetAll()
    {
        // TODO: wire to MediatR query → Application layer
        var students = new[]
        {
            new { Id = Guid.NewGuid(), Name = "Alice Johnson", Grade = "Grade 10" },
            new { Id = Guid.NewGuid(), Name = "Bob Smith",    Grade = "Grade 11" }
        };

        return Ok(new { data = students, total = students.Length });
    }

    /// <summary>
    /// Get a single student by id.
    /// Accessible by: Teacher, SchoolLeader, SuperAdmin, and the Student themselves.
    /// </summary>
    [HttpGet("{id:guid}")]
    [PermissionRole("read:student", StaticRole.Teacher, StaticRole.SchoolLeader, StaticRole.SuperAdmin, StaticRole.Student)]
    public IActionResult GetById(Guid id)
    {
        // TODO: wire to MediatR query
        return Ok(new { Id = id, Name = "Alice Johnson", Grade = "Grade 10", Email = "alice@school.edu" });
    }

    /// <summary>
    /// Create a student profile (business data — the Keycloak user is already created
    /// via Static.Keycloak → POST /users/students).
    /// Accessible by: SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpPost]
    [PermissionRole("create:student", StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult Create([FromBody] CreateStudentRequest request)
    {
        // TODO: wire to MediatR command → Application → Domain → EF Core
        var id = Guid.NewGuid();
        return CreatedAtAction(nameof(GetById), new { id }, new { id, request.KeycloakUserId, request.Grade });
    }

    /// <summary>
    /// Update a student's profile data.
    /// Accessible by: SchoolLeader, SuperAdmin.
    /// </summary>
    [HttpPut("{id:guid}")]
    [PermissionRole("update:student", StaticRole.SchoolLeader, StaticRole.SuperAdmin)]
    public IActionResult Update(Guid id, [FromBody] UpdateStudentRequest request)
    {
        // TODO: wire to MediatR command
        return Ok(new { id, updated = true });
    }

    /// <summary>
    /// Delete a student profile.
    /// Accessible by: SuperAdmin only.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [PermissionRole("delete:student", StaticRole.SuperAdmin)]
    public IActionResult Delete(Guid id)
    {
        // TODO: wire to MediatR command
        return NoContent();
    }

    /// <summary>
    /// A student can view their own profile.
    /// Accessible by: Student (self).
    /// </summary>
    [HttpGet("me")]
    [PermissionRole("read:self", StaticRole.Student)]
    public IActionResult Me()
    {
        var username = User.FindFirst("preferred_username")?.Value ?? "unknown";
        var sub = User.FindFirst("sub")?.Value ?? "unknown";
        var roles = User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                               .Select(c => c.Value);

        return Ok(new { keycloakId = sub, username, roles });
    }
}

public record CreateStudentRequest(string KeycloakUserId, string Grade, string? PhoneNumber);
public record UpdateStudentRequest(string? Grade, string? PhoneNumber);
