using Static.API.Filter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Srs.Commands;
using Static.Application.EndUser.Srs.Queries;
using Static.Domain.Enums;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Enduser.Srs;

/// <summary>
/// SRS (Software Requirements Specification) Editor API.
///
/// Two logical sub-resources:
///   • /api/srs/templates  — read-only catalogue of built-in methodology templates
///   • /api/srs/documents  — CRUD for a user's personal SRS documents and their sections
///
/// All endpoints require a valid Keycloak JWT.
/// Documents and sections are owner-scoped — only the creator can read or modify them.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/srs")]
[RequiresFeature(PlatformFeature.Srs)]
public sealed class SrsController : ApiControllerBase
{
    // ─────────────────────────────────────────────────────────────────────────
    // Templates (read-only, shared across all users)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// List all active SRS templates grouped (implicitly) by methodology.
    /// Use this to populate the "Select a template" picker in the FE.
    /// </summary>
    [HttpGet("templates")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTemplates(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSrsTemplatesQuery(), ct);
        return result.Match<IActionResult>(
            list  => Ok(list),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single template with all its section definitions (title, sample content, guidance).
    /// Use this to preview a template before creating a document from it.
    /// </summary>
    [HttpGet("templates/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSrsTemplateByIdQuery(id), ct);
        return result.Match<IActionResult>(
            template => Ok(template),
            error    => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Documents
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// List all SRS documents owned by the authenticated user (summary — no section content).
    /// Ordered by most recently modified first.
    /// </summary>
    [HttpGet("documents")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDocuments(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSrsDocumentsQuery(), ct);
        return result.Match<IActionResult>(
            list  => Ok(list),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single SRS document with all its sections (full content).
    /// </summary>
    [HttpGet("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocument(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSrsDocumentByIdQuery(id), ct);
        return result.Match<IActionResult>(
            doc   => Ok(doc),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Create a new SRS document.
    ///
    /// If <c>templateId</c> is provided, the document will be pre-populated
    /// with sections from that template (using sample content as a starting point).
    /// If omitted, the document starts empty and sections can be added freely.
    ///
    /// Returns the new document's <c>id</c>.
    /// </summary>
    [HttpPost("documents")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateDocument(
        [FromBody] CreateDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new CreateSrsDocumentCommand(
                request.Title,
                request.Description ?? string.Empty,
                request.Methodology,
                request.TemplateId,
                request.Version),
            ct);

        return result.Match<IActionResult>(
            id    => CreatedAtAction(nameof(GetDocument), new { id }, new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update the metadata of an existing document (title, description, status, version).
    /// Does not affect sections — use the sections endpoints for content changes.
    /// </summary>
    [HttpPut("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDocument(
        Guid id, [FromBody] UpdateDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateSrsDocumentCommand(
                id,
                request.Title,
                request.Description ?? string.Empty,
                request.Status,
                request.Version),
            ct);

        return result.Match<IActionResult>(
            _     => Ok(new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete an SRS document and all its sections.
    /// </summary>
    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteSrsDocumentCommand(id), ct);
        return result.Match<IActionResult>(
            _     => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Export a document as a Markdown string.
    /// The FE can pass this to a markdown-to-PDF library or display it in a preview pane.
    ///
    /// Response Content-Type: <c>text/markdown</c>
    /// </summary>
    [HttpGet("documents/{id:guid}/export")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "text/markdown")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportDocument(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new ExportSrsDocumentCommand(id), ct);
        return result.Match<IActionResult>(
            md    => Content(md, "text/markdown"),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sections (within a document)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Add a new section to an existing document.
    /// Use <c>orderIndex</c> to control position (1-based; gaps are fine — the FE reorders as needed).
    /// Returns the new section's <c>id</c>.
    /// </summary>
    [HttpPost("documents/{documentId:guid}/sections")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddSection(
        Guid documentId, [FromBody] AddSectionRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new AddSrsSectionCommand(
                documentId,
                request.Title,
                request.Content ?? string.Empty,
                request.SectionKey ?? string.Empty,
                request.OrderIndex,
                request.IsRequired),
            ct);

        return result.Match<IActionResult>(
            id    => CreatedAtAction(nameof(GetDocument), new { id = documentId }, new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update the title, content, and order of an existing section.
    /// </summary>
    [HttpPut("documents/{documentId:guid}/sections/{sectionId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSection(
        Guid documentId,
        Guid sectionId,
        [FromBody] UpdateSectionRequest request,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateSrsSectionCommand(
                sectionId,
                documentId,
                request.Title,
                request.Content ?? string.Empty,
                request.SectionKey ?? string.Empty,
                request.OrderIndex),
            ct);

        return result.Match<IActionResult>(
            _     => Ok(new { id = sectionId }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a section from a document.
    /// </summary>
    [HttpDelete("documents/{documentId:guid}/sections/{sectionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSection(
        Guid documentId, Guid sectionId, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteSrsSectionCommand(sectionId, documentId), ct);
        return result.Match<IActionResult>(
            _     => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Publish or un-publish an SRS document so all students can (or can no longer) see it.
    /// Only the owner may call this, and only for teacher-created documents
    /// (<c>isTeacherContent = true</c>). Students' documents cannot be published.
    /// </summary>
    [HttpPatch("documents/{id:guid}/visibility")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetDocumentVisibility(
        Guid id, [FromBody] SetVisibilityRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new SetSrsDocumentVisibilityCommand(id, request.IsPublished), ct);
        return result.Match<IActionResult>(
            ()    => Ok(new { id, request.IsPublished }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Batch-reorder sections within a document.
    /// Send a list of <c>{ sectionId, newOrderIndex }</c> pairs — only the sections
    /// in the list are updated; others are untouched.
    /// Typically called when the user drags and drops sections in the editor.
    /// </summary>
    [HttpPut("documents/{documentId:guid}/sections/reorder")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReorderSections(
        Guid documentId,
        [FromBody] ReorderSectionsRequest request,
        CancellationToken ct)
    {
        var orders = request.Sections
            .Select(s => new SectionOrderItem(s.SectionId, s.NewOrderIndex))
            .ToList();

        var result = await Mediator.Send(new ReorderSrsSectionsCommand(documentId, orders), ct);
        return result.Match<IActionResult>(
            _     => Ok(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request payloads ──────────────────────────────────────────────────────────

public sealed record CreateDocumentRequest(
    string         Title,
    string?        Description,
    SrsMethodology Methodology,
    Guid?          TemplateId,
    string?        Version);

public sealed record UpdateDocumentRequest(
    string            Title,
    string?           Description,
    SrsDocumentStatus Status,
    string            Version);

public sealed record AddSectionRequest(
    string  Title,
    string? Content,
    string? SectionKey,
    int     OrderIndex,
    bool    IsRequired = false);

public sealed record UpdateSectionRequest(
    string  Title,
    string? Content,
    string? SectionKey,
    int     OrderIndex);

public sealed record ReorderSectionsRequest(
    List<SectionOrderEntry> Sections);

public sealed record SectionOrderEntry(
    Guid SectionId,
    int  NewOrderIndex);

/// <summary>Payload for publish / un-publish.</summary>
public sealed record SetVisibilityRequest(bool IsPublished);
