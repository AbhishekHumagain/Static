using Static.API.Configurations;
using Microsoft.AspNetCore.RateLimiting;
using Static.Domain.Enums;
using Static.API.Filter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Uml.Commands;
using Static.Application.EndUser.Uml.Queries;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Enduser.Uml;

/// <summary>
/// UML Editor API — render PlantUML diagrams and manage saved diagrams.
///
/// All endpoints require a valid Keycloak JWT.  Saved diagrams are
/// private to the authenticated user (owner-scoped).
///
/// Base URL: /api/uml
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/uml")]
[RequiresFeature(PlatformFeature.Uml)]
public sealed class UmlController : ApiControllerBase
{
    // ─────────────────────────────────────────────────────────────────────────
    // Render (no persistence)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Render PlantUML text to SVG without saving.
    /// Use this for the live-preview pane in the UML Editor.
    /// </summary>
    /// <remarks>
    /// The response Content-Type is <c>image/svg+xml</c> so the browser /
    /// FE can embed it directly (e.g. <c>&lt;img src="..." /&gt;</c> or inline HTML).
    ///
    /// Example body:
    /// <code>
    /// {
    ///   "content": "@startuml\nAlice -> Bob: Hello\n@enduml"
    /// }
    /// </code>
    /// </remarks>
    [EnableRateLimiting(RateLimitPolicies.Render)]
    [HttpPost("render")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "image/svg+xml")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Render([FromBody] RenderRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new RenderUmlCommand(request.Content), ct);
        return result.Match<IActionResult>(
            svg   => Svg(svg),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Saved diagram CRUD
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// List all diagrams owned by the authenticated user (summary — no content).
    /// Ordered by most-recently modified first.
    /// </summary>
    [HttpGet("diagrams")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDiagrams(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetUmlDiagramsQuery(), ct);
        return result.Match<IActionResult>(
            list  => Ok(list),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single saved diagram (includes full PlantUML content).
    /// Only the owner can access it.
    /// </summary>
    [HttpGet("diagrams/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDiagram(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetUmlDiagramByIdQuery(id), ct);
        return result.Match<IActionResult>(
            diagram => Ok(diagram),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Save a new UML diagram for the authenticated user.
    /// Returns the new diagram's <c>id</c>.
    /// </summary>
    [HttpPost("diagrams")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateDiagram([FromBody] CreateDiagramRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new CreateUmlDiagramCommand(
                request.Title,
                request.Description ?? string.Empty,
                request.Content,
                request.DiagramType),
            ct);

        return result.Match<IActionResult>(
            id    => CreatedAtAction(nameof(GetDiagram), new { id }, new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update an existing saved diagram.
    /// Only the owner can modify it.
    /// </summary>
    [HttpPut("diagrams/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDiagram(Guid id, [FromBody] UpdateDiagramRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateUmlDiagramCommand(
                id,
                request.Title,
                request.Description ?? string.Empty,
                request.Content,
                request.DiagramType),
            ct);

        return result.Match<IActionResult>(
            _     => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Delete (soft-delete) a saved diagram.
    /// Only the owner can delete it.
    /// </summary>
    [HttpDelete("diagrams/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDiagram(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteUmlDiagramCommand(id), ct);
        return result.Match<IActionResult>(
            _     => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Publish or un-publish a UML diagram so all students can (or can no longer) see it.
    /// Only the owner may call this, and only for teacher-created diagrams
    /// (<c>isTeacherContent = true</c>). Students' diagrams cannot be published.
    /// </summary>
    [HttpPatch("diagrams/{id:guid}/visibility")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetDiagramVisibility(
        Guid id, [FromBody] SetDiagramVisibilityRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new SetUmlDiagramVisibilityCommand(id, request.IsPublished), ct);
        return result.Match<IActionResult>(
            ()    => Ok(new { id, request.IsPublished }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Render a saved diagram to SVG on demand.
    /// Returns SVG identical to <c>POST /api/uml/render</c> but uses the stored content.
    /// Only the owner can render it.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.Render)]
    [HttpGet("diagrams/{id:guid}/render")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "image/svg+xml")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> RenderSavedDiagram(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RenderSavedDiagramQuery(id), ct);
        return result.Match<IActionResult>(
            svg   => Svg(svg),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// An SVG response that cannot act as a page.
    /// <para>
    /// An SVG is a document: opened directly, any script in it runs with this origin's
    /// access. The diagram text comes from users, and a teacher's published diagram is
    /// shown to every student, so the browser is told to treat it as inert content.
    /// </para>
    /// </summary>
    private ContentResult Svg(string svg)
    {
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
        Response.Headers.XContentTypeOptions   = "nosniff";
        return Content(svg, "image/svg+xml");
    }
}

// ── Request record types ──────────────────────────────────────────────────────

/// <summary>Payload for the live-render endpoint.</summary>
public sealed record RenderRequest(string Content);

/// <summary>Payload for creating a new saved diagram.</summary>
public sealed record CreateDiagramRequest(
    string  Title,
    string? Description,
    string  Content,
    string  DiagramType);

/// <summary>Payload for updating a saved diagram.</summary>
public sealed record UpdateDiagramRequest(
    string  Title,
    string? Description,
    string  Content,
    string  DiagramType);

/// <summary>Payload for publish / un-publish.</summary>
public sealed record SetDiagramVisibilityRequest(bool IsPublished);
