using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Playground.Commands;
using Static.Application.EndUser.Playground.Queries;
using Static.Domain.Enums;

namespace Static.API.Controllers.EndUser.Playground;

/// <summary>
/// Code Playground — browse lessons on OOP, SOLID, and Design Patterns and execute Python code snippets in a sandbox.
/// </summary>
[Route("api/playground")]
public sealed class PlaygroundController : ApiControllerBase
{
    /// <summary>
    /// Get all published lessons, optionally filtered by category.
    /// </summary>
    /// <param name="category">1 = OOP, 2 = SOLID, 3 = DesignPatterns</param>
    [HttpGet("lessons")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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
    /// </summary>
    [HttpGet("lessons/{lessonId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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
    /// Maximum code length: 10,000 characters. Execution timeout: 5 seconds.
    /// </summary>
    [HttpPost("execute")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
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
