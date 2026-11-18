using Static.API.Configurations;
using Microsoft.AspNetCore.RateLimiting;
using Static.API.Filter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.Backoffice.Playground.Analytics;
using Static.Application.Backoffice.Playground.Commands;
using Static.Application.EndUser.Playground.Queries;
using Static.Domain.Enums;
using System.Text.Json;

namespace Static.API.Controllers.Backoffice.Playground;

/// <summary>
/// Playground management — Teachers author every part of a lesson: lesson header, content blocks
/// (Concept / Visualize), code examples and their walkthrough steps, "Try It" challenges and quizzes.
/// SuperAdmin can do everything a Teacher can.
/// </summary>
[Route("api-bo/playground")]
[RequiresFeature(PlatformFeature.Playground)]
[Authorize(Roles = "Teacher,SuperAdmin")]
public sealed class PlaygroundAdminController : ApiControllerBase
{
    // ── Analytics ─────────────────────────────────────────────────────────────

    /// <summary>
    /// How students are progressing: learners, lessons started and completed, and quiz
    /// accuracy, overall and per lesson. Progress saved by teachers and admins is left out.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpGet("analytics")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAnalytics(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetPlaygroundAnalyticsQuery(), ct);
        return result.Match<IActionResult>(
            analytics => Ok(analytics),
            error     => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ── Lessons ───────────────────────────────────────────────────────────────

    /// <summary>
    /// List lessons including unpublished drafts, optionally filtered by category.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpGet("lessons")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetLessons([FromQuery] LessonCategory? category, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetLessonsQuery(category, IncludeUnpublished: true), ct);
        return result.Match<IActionResult>(
            lessons => Ok(lessons),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a lesson for editing — includes drafts, challenge solutions and quiz answers.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpGet("lessons/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLesson(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetLessonByIdQuery(id, AsTeacher: true), ct);
        return result.Match<IActionResult>(
            lesson => Ok(lesson),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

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

    /// <summary>
    /// Publish or un-publish a lesson so students can (or can no longer) see it.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPatch("lessons/{id:guid}/publish")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PublishLesson(
        Guid id, [FromBody] PublishLessonRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new PublishLessonCommand(id, request.IsPublished), ct);
        return result.Match<IActionResult>(
            ()    => Ok(new { id, request.IsPublished }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update a lesson's title, description, difficulty, estimated minutes and order.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("lessons/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateLesson(
        Guid id, [FromBody] UpdateLessonRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UpdateLessonCommand(
            id, request.Title, request.Description, request.Difficulty,
            request.EstimatedMinutes, request.OrderIndex, request.GroupName), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a lesson.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpDelete("lessons/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteLesson(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteLessonCommand(id), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ── Content Blocks (Concept / Visualize steps) ────────────────────────────

    /// <summary>
    /// Add a content block (definition, rich text, table, image, video, diagram, callout, key points).
    /// The shape of <c>data</c> depends on <c>blockType</c>.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPost("blocks")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateContentBlock(
        [FromBody] CreateContentBlockCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update a content block.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("blocks/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateContentBlock(
        Guid id, [FromBody] UpdateContentBlockRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UpdateContentBlockCommand(
            id, request.Step, request.BlockType, request.Title, request.Data, request.OrderIndex), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a content block.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpDelete("blocks/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteContentBlock(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteContentBlockCommand(id), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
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
    /// Save the code of an example after a teacher has tested it.
    /// The API automatically executes the code and stores the output as ExpectedOutput.
    /// Returns the saved code and the captured output so the frontend can display it.
    /// Teacher workflow: edit code → POST /api/playground/execute (preview) → PATCH here (persist).
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.CodeExecution)]
    [HttpPatch("examples/{id:guid}/save")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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
            new SaveCodeExampleCommand(id, request.Code), ct);

        return result.Match<IActionResult>(
            saved => Ok(saved),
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

    /// <summary>
    /// Replace the guided walkthrough steps of a code example.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("examples/{id:guid}/walkthrough")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateWalkthrough(
        Guid id, [FromBody] UpdateWalkthroughRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UpdateWalkthroughCommand(id, request.Steps), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a code example.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpDelete("examples/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCodeExample(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteCodeExampleCommand(id), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
    // ── Challenges (Try It step) ──────────────────────────────────────────────

    /// <summary>
    /// Add a "Try It" challenge with starter code, solution, hints and test cases.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPost("challenges")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateChallenge(
        [FromBody] CreateChallengeCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update a challenge.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("challenges/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateChallenge(
        Guid id, [FromBody] UpdateChallengeRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UpdateChallengeCommand(
            id, request.Title, request.Instructions, request.Difficulty, request.StarterCode,
            request.SolutionCode, request.Hints, request.TestCases, request.OrderIndex), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a challenge.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpDelete("challenges/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteChallenge(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteChallengeCommand(id), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ── Quiz (Quiz step) ──────────────────────────────────────────────────────

    /// <summary>
    /// Add a multiple-choice quiz question.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPost("quiz")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateQuizQuestion(
        [FromBody] CreateQuizQuestionCommand command, CancellationToken ct)
    {
        var result = await Mediator.Send(command, ct);
        return result.Match<IActionResult>(
            id    => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update a quiz question.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpPut("quiz/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateQuizQuestion(
        Guid id, [FromBody] UpdateQuizQuestionRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UpdateQuizQuestionCommand(
            id, request.Question, request.CodeSnippet, request.Options,
            request.CorrectOptionIndex, request.Explanation, request.OrderIndex), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a quiz question.
    /// Accessible by: Teacher, SuperAdmin.
    /// </summary>
    [HttpDelete("quiz/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteQuizQuestion(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteQuizQuestionCommand(id), ct);
        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

/// <summary>Payload for publish / un-publish a lesson.</summary>
public sealed record PublishLessonRequest(bool IsPublished);

/// <summary>Save request — only send the code. Output is captured automatically by running it.</summary>
public sealed record SaveCodeExampleRequest(string Code);

/// <summary>Full code example update payload.</summary>
public sealed record UpdateCodeExampleRequest(
    string Title,
    string Description,
    string Code,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable);

/// <summary>Lesson header update payload.</summary>
public sealed record UpdateLessonRequest(
    string Title,
    string Description,
    string Difficulty,
    int EstimatedMinutes,
    int OrderIndex,
    string? GroupName = null);

/// <summary>Content block update payload.</summary>
public sealed record UpdateContentBlockRequest(
    LessonStep Step,
    ContentBlockType BlockType,
    string? Title,
    JsonElement Data,
    int OrderIndex);

/// <summary>Walkthrough steps payload (JSON array).</summary>
public sealed record UpdateWalkthroughRequest(JsonElement Steps);

/// <summary>Challenge update payload.</summary>
public sealed record UpdateChallengeRequest(
    string Title,
    string Instructions,
    string Difficulty,
    string StarterCode,
    string SolutionCode,
    List<string> Hints,
    List<ChallengeTestCaseInput> TestCases,
    int OrderIndex);

/// <summary>Quiz question update payload.</summary>
public sealed record UpdateQuizQuestionRequest(
    string Question,
    string? CodeSnippet,
    List<string> Options,
    int CorrectOptionIndex,
    string Explanation,
    int OrderIndex);
