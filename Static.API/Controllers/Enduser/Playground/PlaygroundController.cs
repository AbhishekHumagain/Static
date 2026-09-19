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
    /// <param name="category">OOP, SOLID or DesignPatterns (or 1 / 2 / 3); omit for all</param>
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
    /// Get a single published lesson with everything needed for its five learning steps:
    /// content blocks (Concept / Visualize), code examples with walkthrough steps,
    /// "Try It" challenges and quiz questions. Challenge solutions and quiz answers are omitted.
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

    /// <summary>
    /// Grade "Try It" code against the challenge's test cases. Nothing is saved.
    /// Accessible by: Student, Teacher.
    /// </summary>
    [HttpPost("challenges/{challengeId:guid}/run")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RunChallengeTests(
        Guid challengeId,
        [FromBody] RunChallengeRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new GradeChallengeCommand(challengeId, request.Code, IncludeUnpublished: IsTeacher), ct);
        return result.Match<IActionResult>(
            run   => Ok(run),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Reveal the reference solution of a challenge.
    /// Accessible by: Student, Teacher.
    /// </summary>
    [HttpGet("challenges/{challengeId:guid}/solution")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChallengeSolution(Guid challengeId, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new GetChallengeSolutionQuery(challengeId, IncludeUnpublished: IsTeacher), ct);
        return result.Match<IActionResult>(
            solution => Ok(solution),
            error    => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Check a quiz answer. Returns whether it was correct, the correct option and the explanation.
    /// Accessible by: Student, Teacher.
    /// </summary>
    [HttpPost("quiz/{questionId:guid}/answer")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnswerQuizQuestion(
        Guid questionId,
        [FromBody] QuizAnswerRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new CheckQuizAnswerQuery(questionId, request.SelectedOptionIndex), ct);
        return result.Match<IActionResult>(
            answer => Ok(answer),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Teachers may preview and test draft (unpublished) lessons.</summary>
    private bool IsTeacher => User.IsInRole("Teacher");
}

/// <summary>Code execution request payload.</summary>
public sealed record ExecuteCodeRequest(
    string Code,
    string? Language = "python");

/// <summary>"Try It" grading request — the student's full code.</summary>
public sealed record RunChallengeRequest(string Code);

/// <summary>Quiz answer request — zero-based option index.</summary>
public sealed record QuizAnswerRequest(int SelectedOptionIndex);
