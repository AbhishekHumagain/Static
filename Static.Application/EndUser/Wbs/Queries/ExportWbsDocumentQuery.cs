using System.Text;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>
/// Exports a WBS document as an indented Markdown outline.
/// Each tree level is represented by heading depth (H1 = root, H2 = level 1, etc.)
/// with a WBS code prefix and optional metadata blockquote.
/// </summary>
public sealed record ExportWbsDocumentQuery(Guid Id) : IQuery<string>;

internal sealed class ExportWbsDocumentQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : IQueryHandler<ExportWbsDocumentQuery, string>
{
    // Private projection record — avoids nullable-key issues with anonymous types in dictionaries
    private sealed record NodeRow(
        Guid          Id,
        Guid?         ParentNodeId,
        string        Title,
        string        Description,
        string        WbsCode,
        WbsNodeType   NodeType,
        WbsNodeStatus Status,
        int?          DurationDays,
        string?       AssignedTo,
        int           OrderIndex);

    public async Task<Result<string>> Handle(
        ExportWbsDocumentQuery request, CancellationToken cancellationToken)
    {
        var doc = await documentRepo.GetAllNoTracking()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .Select(d => new
            {
                d.Title,
                d.Description,
                d.Version,
                d.Status,
                d.Methodology,
                d.OwnerId,
                d.IsPublished,
                d.IsTeacherContent,
                Nodes = d.Nodes
                    .Where(n => !n.IsDeleted)
                    .Select(n => new NodeRow(
                        n.Id,
                        n.ParentNodeId,
                        n.Title,
                        n.Description,
                        n.WbsCode,
                        n.NodeType,
                        n.Status,
                        n.DurationDays,
                        n.AssignedTo,
                        n.OrderIndex))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null)
            return WbsErrors.DocumentNotFound;

        // The same rule as opening it: the owner, or anyone once a teacher has published it.
        // Being able to read a document but not export it made no sense.
        if (doc.OwnerId != currentUser.UserId && !(doc.IsPublished && doc.IsTeacherContent))
            return WbsErrors.DocumentNotFound;

        var sb = new StringBuilder();
        sb.AppendLine($"# {doc.Title}");
        sb.AppendLine();
        sb.AppendLine($"**Version:** {doc.Version} | **Status:** {doc.Status} | **Methodology:** {doc.Methodology}");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(doc.Description))
        {
            sb.AppendLine($"**Description:** {doc.Description}");
            sb.AppendLine();
        }
        sb.AppendLine("---");
        sb.AppendLine();

        // Separate roots from children — never use null as a dictionary key
        var rootNodes = doc.Nodes
            .Where(n => !n.ParentNodeId.HasValue)
            .OrderBy(n => n.OrderIndex)
            .ToList();

        var byParent = doc.Nodes
            .Where(n => n.ParentNodeId.HasValue)
            .GroupBy(n => n.ParentNodeId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(n => n.OrderIndex).ToList());

        // Recursive DFS render
        void Render(IEnumerable<NodeRow> children, int depth)
        {
            foreach (var node in children)
            {
                var heading = new string('#', Math.Min(depth + 1, 6));
                var code    = string.IsNullOrWhiteSpace(node.WbsCode) ? string.Empty : $"{node.WbsCode} ";
                sb.AppendLine($"{heading} {code}{node.Title}");
                sb.AppendLine();
                if (!string.IsNullOrWhiteSpace(node.Description))
                {
                    sb.AppendLine(node.Description);
                    sb.AppendLine();
                }
                var meta = new List<string>();
                if (node.DurationDays.HasValue) meta.Add($"⏱ {node.DurationDays} day(s)");
                if (!string.IsNullOrWhiteSpace(node.AssignedTo)) meta.Add($"👤 {node.AssignedTo}");
                meta.Add($"📌 {node.Status}");
                sb.AppendLine($"> {string.Join(" | ", meta)}");
                sb.AppendLine();
                if (byParent.TryGetValue(node.Id, out var grandchildren))
                    Render(grandchildren, depth + 1);
            }
        }

        Render(rootNodes, 1);

        return Result<string>.From(sb.ToString());
    }
}
