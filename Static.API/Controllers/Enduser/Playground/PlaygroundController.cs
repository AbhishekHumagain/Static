using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Playground.Commands;
using Static.Application.EndUser.Playground.Queries;
using Static.Domain.Enums;

namespace Static.API.Controllers.EndUser.Playground;

/// <summary>
/// Code Playground — browse OOP, SOLID, and Design Pattern lessons and run Python code in a sandbox.
/// Accessible to Students and Teachers.
/// </summary>
[Route("api/playground")]
[Authorize(Roles = "Student,Teacher")]
public sealed class PlaygroundController : ApiControllerBase
{
    /// <summary>
    /// Get all published lessons, optionally filtered by category.
    /// Accessible by: Student, Teacher.
    /// </summary>
    /// <param name="category">1 = OOP, 2 = SOLID, 3 = DesignPatterns (omit for all)</param>
    [HttpGet("lessons")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetLessons(
        [FromQuery] LessonCategory? category,
        CancellationToken ct)
    {
        var result = await Mediator.Send(new GetLessonsQuery(category), ct);
        return result.Match<IActionResult>(
            lessons => Ok(lessons),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single lesson with all its code examples.
    /// Accessible by: Student, Teacher.
    /// </summary>
    [HttpGet("lessons/{lessonId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLesson(Guid lessonId, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetLessonByIdQuery(lessonId), ct);
        return result.Match<IActionResult>(
            lesson => Ok(lesson),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Execute a Python code snippet in a sandboxed environment and return stdout/stderr.
    /// Accessible by: Student (view and run), Teacher (test before saving).
    /// Max code length: 10,000 characters. Execution timeout: 10 seconds.
    /// </summary>
    [HttpPost("execute")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExecuteCode(
        [FromBody] ExecuteCodeRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new ExecuteCodeCommand(request.Code, request.Language ?? "python"), ct);

        return result.Match<IActionResult>(
            output => Ok(output),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

/// <summary>Code execution request payload.</summary>
public sealed record ExecuteCodeRequest(
    string Code,
    string? Language = "python");
