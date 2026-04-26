using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Wbs.Dtos;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>Returns the full WBS document including the complete nested node tree.</summary>
public sealed record GetWbsDocumentByIdQuery(Guid Id) : IQuery<WbsDocumentDto>;

internal sealed class GetWbsDocumentByIdQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : IQueryHandler<GetWbsDocumentByIdQuery, WbsDocumentDto>
{
    public async Task<Result<WbsDocumentDto>> Handle(
        GetWbsDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var doc = await documentRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .Select(d => new
            {
                d.Id,
                d.Title,
                d.Description,
                d.Methodology,
                d.Status,
                d.Version,
                d.OwnerId,
                d.TemplateId,
                d.IsPublished,
                d.IsTeacherContent,
                d.CreationTime,
                d.LastModificationTime,
                Nodes = d.Nodes
                    .Where(n => !n.IsDeleted)
                    .Select(n => new
                    {
                        n.Id,
                        n.DocumentId,
                        n.ParentNodeId,
                        n.Title,
                        n.Description,
                        n.NodeType,
                        n.Status,
                        n.OrderIndex,
                        n.Level,
                        n.WbsCode,
                        n.Color,
                        n.DurationDays,
                        n.AssignedTo,
                        n.PositionX,
                        n.PositionY,
                        n.CreationTime,
                        n.LastModificationTime
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null)
            return WbsErrors.DocumentNotFound;

        // Accessible if: own item  OR  published teacher content
        var canAccess = doc.OwnerId == userId || (doc.IsPublished && doc.IsTeacherContent);
        if (!canAccess)
            return WbsErrors.DocumentNotFound; // 404 — don't leak existence

        var flatDtos = doc.Nodes
            .Select(n => new WbsNodeDto(
                n.Id, n.DocumentId, n.ParentNodeId,
                n.Title, n.Description,
                n.NodeType, n.NodeType.ToString(),
                n.Status, n.Status.ToString(),
                n.OrderIndex, n.Level, n.WbsCode,
                n.Color, n.DurationDays, n.AssignedTo,
                n.PositionX, n.PositionY,
                n.CreationTime, n.LastModificationTime, []))
            .ToList();

        var roots = BuildTree(flatDtos);

        return Result<WbsDocumentDto>.From(new WbsDocumentDto(
            doc.Id,
            doc.Title,
            doc.Description,
            doc.Methodology,
            doc.Methodology.ToString(),
            doc.Status,
            doc.Status.ToString(),
            doc.Version,
            doc.OwnerId,
            doc.TemplateId,
            doc.IsPublished,
            doc.IsTeacherContent,
            roots,
            doc.CreationTime,
            doc.LastModificationTime));
    }

    private static List<WbsNodeDto> BuildTree(List<WbsNodeDto> flat)
    {
        var roots    = flat.Where(n => n.ParentNodeId is null)
                           .OrderBy(n => n.OrderIndex)
                           .ToList();

        var byParent = flat.Where(n => n.ParentNodeId.HasValue)
                           .GroupBy(n => n.ParentNodeId!.Value)
                           .ToDictionary(g => g.Key, g => g.OrderBy(n => n.OrderIndex).ToList());

        List<WbsNodeDto> Attach(WbsNodeDto node)
        {
            if (!byParent.TryGetValue(node.Id, out var kids)) return [];
            return kids.Select(c => c with { Children = Attach(c) }).ToList();
        }

        return roots.Select(r => r with { Children = Attach(r) }).ToList();
    }
}
