using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Wbs.Dtos;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>Returns a single WBS template with its full node tree for preview.</summary>
public sealed record GetWbsTemplateByIdQuery(Guid Id) : IQuery<WbsTemplateDto>;

internal sealed class GetWbsTemplateByIdQueryHandler(
    IGenericRepository<WbsTemplate> templateRepo)
    : IQueryHandler<GetWbsTemplateByIdQuery, WbsTemplateDto>
{
    public async Task<Result<WbsTemplateDto>> Handle(
        GetWbsTemplateByIdQuery request, CancellationToken cancellationToken)
    {
        var template = await templateRepo.GetAll()
            .Where(t => t.Id == request.Id && t.IsActive && !t.IsDeleted)
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.Description,
                t.Methodology,
                Nodes = t.Nodes
                    .Where(n => !n.IsDeleted)
                    .Select(n => new
                    {
                        n.Id,
                        n.TemplateId,
                        n.ParentNodeId,
                        n.Title,
                        n.Description,
                        n.NodeType,
                        n.WbsCode,
                        n.OrderIndex,
                        n.Level,
                        n.Color
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (template is null)
            return WbsErrors.TemplateNotFound;

        // Build nested tree from flat list
        var nodeDtos = template.Nodes
            .Select(n => new WbsTemplateNodeDto(
                n.Id,
                n.TemplateId,
                n.ParentNodeId,
                n.Title,
                n.Description,
                n.NodeType,
                n.NodeType.ToString(),
                n.WbsCode,
                n.OrderIndex,
                n.Level,
                n.Color,
                []))
            .ToList();

        var roots = BuildTree(nodeDtos);

        return Result<WbsTemplateDto>.From(new WbsTemplateDto(
            template.Id,
            template.Name,
            template.Description,
            template.Methodology,
            template.Methodology.ToString(),
            roots));
    }

    private static List<WbsTemplateNodeDto> BuildTree(List<WbsTemplateNodeDto> flat)
    {
        // Separate roots from children — never use null as a dictionary key
        var roots    = flat.Where(n => n.ParentNodeId is null)
                           .OrderBy(n => n.OrderIndex)
                           .ToList();

        var byParent = flat.Where(n => n.ParentNodeId.HasValue)
                           .GroupBy(n => n.ParentNodeId!.Value)
                           .ToDictionary(g => g.Key, g => g.OrderBy(n => n.OrderIndex).ToList());

        List<WbsTemplateNodeDto> Attach(WbsTemplateNodeDto node)
        {
            if (!byParent.TryGetValue(node.Id, out var kids)) return [];
            return kids.Select(c => c with { Children = Attach(c) }).ToList();
        }

        return roots.Select(r => r with { Children = Attach(r) }).ToList();
    }
}
