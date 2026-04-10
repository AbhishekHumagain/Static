using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.Backoffice.Playground.Commands;

namespace Static.API.Controllers.Backoffice.Playground;

/// <summary>
/// Playground management — Teachers can create lessons, add/update/save code examples.
/// SuperAdmin can do everything a Teacher can.
/// </summary>
[Route("api-bo/playground")]
[Authorize(Roles = "Teacher,SuperAdmin")]
public sealed class PlaygroundAdminController : ApiControllerBase
{
    // ── Lessons ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Create a new lesson (title, description, category, order).
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPost("lessons")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateLesson(
        [FromBody] CreateLessonCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ── Code Examples ─────────────────────────────────────────────────────────

    /// <summary>
    /// Add a new code example to an existing lesson.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPost("examples")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCodeExample(
        [FromBody] CreateCodeExampleCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Save (patch) the code and expected output of a code example after testing.
    /// Teacher workflow: run code via POST /api/playground/execute → verify output → call this endpoint to persist.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPatch("examples/{id:guid}/save")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SaveCodeExample(
        Guid id,
        [FromBody] SaveCodeExampleRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new SaveCodeExampleCommand(id, request.Code, request.ExpectedOutput), ct);

        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Full update of a code example (title, description, code, order, editable flag).
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("examples/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCodeExample(
        Guid id,
        [FromBody] UpdateCodeExampleRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateCodeExampleCommand(
                id,
                request.Title,
                request.Description,
                request.Code,
                request.ExpectedOutput,
                request.OrderIndex,
                request.IsEditable), ct);

        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

/// <summary>Patch just the code and expected output after a teacher tests it.</summary>
public sealed record SaveCodeExampleRequest(
    string Code,
    string? ExpectedOutput);

/// <summary>Full code example update payload.</summary>
public sealed record UpdateCodeExampleRequest(
    string Title,
    string Description,
    string Code,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable);
