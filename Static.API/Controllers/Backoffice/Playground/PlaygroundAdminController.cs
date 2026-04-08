using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.Backoffice.Playground.Commands;

namespace Static.API.Controllers.Backoffice.Playground;

/// <summary>
/// Backoffice — manage lessons and code examples in the Code Playground.
/// </summary>
[Route("api-bo/playground")]
[Authorize(Roles = "SuperAdmin,SchoolLeader")]
public sealed class PlaygroundAdminController : ApiControllerBase
{
    // ── Lessons ───────────────────────────────────────────────────────────────

    /// <summary>Create a new lesson.</summary>
    [HttpPost("lessons")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateLesson(
        [FromBody] CreateLessonCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ── Code Examples ─────────────────────────────────────────────────────────

    /// <summary>Add a code example to an existing lesson.</summary>
    [HttpPost("examples")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCodeExample(
        [FromBody] CreateCodeExampleCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Update an existing code example.</summary>
    [HttpPut("examples/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

public sealed record UpdateCodeExampleRequest(
    string Title,
    string Description,
    string Code,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable);
