using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Srs.Dtos;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Srs.Queries;

/// <summary>Returns all active SRS templates as summary items.</summary>
public sealed record GetSrsTemplatesQuery : IQuery<List<SrsTemplateSummaryDto>>;

internal sealed class GetSrsTemplatesQueryHandler(
    IGenericRepository<SrsTemplate> templateRepo)
    : IQueryHandler<GetSrsTemplatesQuery, List<SrsTemplateSummaryDto>>
{
    public async Task<Result<List<SrsTemplateSummaryDto>>> Handle(
        GetSrsTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = await templateRepo.GetAll()
            .Where(t => t.IsActive && !t.IsDeleted)
            .Select(t => new SrsTemplateSummaryDto(
                t.Id,
                t.Name,
                t.Description,
                t.Methodology,
                t.Methodology.ToString(),
                t.SectionDefinitions.Count(s => !s.IsDeleted)))
            .ToListAsync(cancellationToken);

        return Result<List<SrsTemplateSummaryDto>>.From(templates);
    }
}
