using Static.API.Filter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Wbs.Commands;
using Static.Application.EndUser.Wbs.Queries;
using Static.Domain.Enums;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Enduser.Wbs;

/// <summary>
/// WBS (Work Breakdown Structure) Planner API.
///
/// Two logical sub-resources:
///   • /api/wbs/templates  — read-only catalogue of built-in methodology templates
///   • /api/wbs/documents  — CRUD for a user's personal WBS documents and their node trees
///
/// The node tree models a draw.io-style hierarchical canvas:
///   • Each node carries optional (x, y) canvas coordinates for manual layout.
///   • The GET document endpoint returns a fully nested tree (root nodes → children → …).
///   • Use PUT .../nodes/{id}/move  to reparent a node (drag to a different branch).
///   • Use PUT .../nodes/positions  to batch-persist canvas coordinates after a drag.
///
/// All endpoints require a valid Keycloak JWT.
/// Documents and nodes are owner-scoped — only the creator can read or modify them.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/wbs")]
[RequiresFeature(PlatformFeature.Wbs)]
public sealed class WbsController : ApiControllerBase
{
    // ─────────────────────────────────────────────────────────────────────────
    // Templates (read-only, shared across all users)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// List all active WBS templates.
    /// Use this to populate the "Select a template" picker in the FE.
    /// Each entry includes a node count so the user can gauge template complexity.
    /// </summary>
    [HttpGet("templates")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTemplates(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetWbsTemplatesQuery(), ct);
        return result.Match<IActionResult>(
            list  => Ok(list),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single template with its full nested node tree.
    /// Use this to preview a template before creating a document from it.
    /// The response <c>nodes</c> array contains only root-level nodes;
    /// each node's <c>children</c> array holds its descendants recursively.
    /// </summary>
    [HttpGet("templates/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetWbsTemplateByIdQuery(id), ct);
        return result.Match<IActionResult>(
            template => Ok(template),
            error    => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Documents
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// List all WBS documents owned by the authenticated user (summary — no node content).
    /// Ordered by most recently modified first.
    /// </summary>
    [HttpGet("documents")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDocuments(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetWbsDocumentsQuery(), ct);
        return result.Match<IActionResult>(
            list  => Ok(list),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Get a single WBS document with its full nested node tree.
    /// The response <c>nodes</c> array contains only root-level nodes;
    /// each node's <c>children</c> array holds its descendants recursively.
    /// Nodes include canvas coordinates (<c>positionX</c>, <c>positionY</c>) when set.
    /// </summary>
    [HttpGet("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocument(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetWbsDocumentByIdQuery(id), ct);
        return result.Match<IActionResult>(
            doc   => Ok(doc),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Create a new WBS document.
    ///
    /// If <c>templateId</c> is provided the document will be pre-populated with a
    /// clone of that template's entire node tree (WBS codes, types, and colours preserved).
    /// If omitted, the document starts empty and nodes can be added freely.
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
            new CreateWbsDocumentCommand(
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
    /// Does not affect nodes — use the node endpoints for structural changes.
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
            new UpdateWbsDocumentCommand(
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
    /// Publish or un-publish a WBS document so all students can (or can no longer) see it.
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
        Guid id, [FromBody] SetWbsVisibilityRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new SetWbsDocumentVisibilityCommand(id, request.IsPublished), ct);
        return result.Match<IActionResult>(
            ()    => Ok(new { id, request.IsPublished }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Soft-delete a WBS document and all its nodes.</summary>
    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteWbsDocumentCommand(id), ct);
        return result.Match<IActionResult>(
            _     => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Export a WBS document as an indented Markdown outline.
    /// Each tree level maps to heading depth (H1 = root, H2 = level 1, …).
    /// Includes WBS codes, node status, duration, and assignee as blockquote metadata.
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
        var result = await Mediator.Send(new ExportWbsDocumentCommand(id), ct);
        return result.Match<IActionResult>(
            md    => Content(md, "text/markdown"),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Nodes (within a document)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Add a new node to an existing document.
    ///
    /// Set <c>parentNodeId</c> to attach the node as a child of an existing node.
    /// Leave it null to create a root-level node (use sparingly — most documents
    /// have a single root).
    ///
    /// The API computes <c>level</c> automatically from the parent's depth.
    /// Returns the new node's <c>id</c>.
    /// </summary>
    [HttpPost("documents/{documentId:guid}/nodes")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddNode(
        Guid documentId, [FromBody] AddNodeRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new AddWbsNodeCommand(
                documentId,
                request.ParentNodeId,
                request.Title,
                request.Description ?? string.Empty,
                request.NodeType,
                request.WbsCode ?? string.Empty,
                request.OrderIndex,
                request.Color,
                request.DurationDays,
                request.AssignedTo),
            ct);

        return result.Match<IActionResult>(
            id    => CreatedAtAction(nameof(GetDocument), new { id = documentId }, new { id }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update an existing node's content and metadata.
    /// Use this for title, description, type, status, WBS code, colour,
    /// duration, assignee, and canvas position changes.
    /// To change a node's parent use the dedicated <c>move</c> endpoint instead.
    /// </summary>
    [HttpPut("documents/{documentId:guid}/nodes/{nodeId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateNode(
        Guid documentId, Guid nodeId,
        [FromBody] UpdateNodeRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateWbsNodeCommand(
                nodeId,
                documentId,
                request.Title,
                request.Description ?? string.Empty,
                request.NodeType,
                request.Status,
                request.WbsCode ?? string.Empty,
                request.OrderIndex,
                request.Color,
                request.DurationDays,
                request.AssignedTo,
                request.PositionX,
                request.PositionY),
            ct);

        return result.Match<IActionResult>(
            _     => Ok(new { id = nodeId }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Soft-delete a node and all of its descendants.
    /// Root nodes (those with no parent) cannot be deleted — delete the document instead.
    /// </summary>
    [HttpDelete("documents/{documentId:guid}/nodes/{nodeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNode(
        Guid documentId, Guid nodeId, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteWbsNodeCommand(nodeId, documentId), ct);
        return result.Match<IActionResult>(
            _     => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Move a node to a new parent (reparent) and assign it a new order index.
    /// All descendants move with the node; their <c>level</c> values are adjusted automatically.
    ///
    /// Set <c>newParentId</c> to null to promote the node to root level.
    /// The API prevents circular references (moving a node into its own subtree).
    ///
    /// This is the primary "drag to a different branch" operation on the canvas.
    /// </summary>
    [HttpPut("documents/{documentId:guid}/nodes/{nodeId:guid}/move")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MoveNode(
        Guid documentId, Guid nodeId,
        [FromBody] MoveNodeRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new MoveWbsNodeCommand(nodeId, documentId, request.NewParentId, request.NewOrderIndex),
            ct);

        return result.Match<IActionResult>(
            _     => Ok(new { id = nodeId }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Batch-update canvas (x, y) positions for multiple nodes in a single request.
    /// Called after the user finishes dragging nodes on the draw.io-style canvas.
    /// Only nodes present in the list are updated; others are untouched.
    /// Pass <c>positionX</c> / <c>positionY</c> as null to switch a node back to auto-layout.
    /// </summary>
    [HttpPut("documents/{documentId:guid}/nodes/positions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateNodePositions(
        Guid documentId,
        [FromBody] UpdateNodePositionsRequest request,
        CancellationToken ct)
    {
        var positions = request.Nodes
            .Select(n => new NodePositionUpdate(n.NodeId, n.PositionX, n.PositionY))
            .ToList();

        var result = await Mediator.Send(
            new BatchUpdateNodePositionsCommand(documentId, positions), ct);

        return result.Match<IActionResult>(
            _     => Ok(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request payloads ──────────────────────────────────────────────────────────

public sealed record CreateDocumentRequest(
    string         Title,
    string?        Description,
    WbsMethodology Methodology,
    Guid?          TemplateId,
    string?        Version);

public sealed record UpdateDocumentRequest(
    string            Title,
    string?           Description,
    WbsDocumentStatus Status,
    string            Version);

public sealed record AddNodeRequest(
    Guid?        ParentNodeId,
    string       Title,
    string?      Description,
    WbsNodeType  NodeType,
    string?      WbsCode,
    int          OrderIndex,
    string?      Color,
    int?         DurationDays,
    string?      AssignedTo);

public sealed record UpdateNodeRequest(
    string        Title,
    string?       Description,
    WbsNodeType   NodeType,
    WbsNodeStatus Status,
    string?       WbsCode,
    int           OrderIndex,
    string?       Color,
    int?          DurationDays,
    string?       AssignedTo,
    double?       PositionX,
    double?       PositionY);

public sealed record MoveNodeRequest(
    Guid? NewParentId,
    int   NewOrderIndex);

public sealed record UpdateNodePositionsRequest(
    List<NodePositionEntry> Nodes);

public sealed record NodePositionEntry(
    Guid   NodeId,
    double PositionX,
    double PositionY);

/// <summary>Payload for publish / un-publish.</summary>
public sealed record SetWbsVisibilityRequest(bool IsPublished);
