using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Wbs.Dtos;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>Returns a summary list of all active WBS templates for the template picker.</summary>
public sealed record GetWbsTemplatesQuery : IQuery<List<WbsTemplateSummaryDto>>;

internal sealed class GetWbsTemplatesQueryHandler(
    IGenericRepository<WbsTemplate> templateRepo)
    : IQueryHandler<GetWbsTemplatesQuery, List<WbsTemplateSummaryDto>>
{
    public async Task<Result<List<WbsTemplateSummaryDto>>> Handle(
        GetWbsTemplatesQuery request, CancellationToken cancellationToken)
    {
        var list = await templateRepo.GetAll()
            .Where(t => t.IsActive && !t.IsDeleted)
            .OrderBy(t => t.Methodology)
            .Select(t => new WbsTemplateSummaryDto(
                t.Id,
                t.Name,
                t.Description,
                t.Methodology,
                t.Methodology.ToString(),
                t.Nodes.Count(n => !n.IsDeleted)))
            .ToListAsync(cancellationToken);

        return Result<List<WbsTemplateSummaryDto>>.From(list);
    }
}
