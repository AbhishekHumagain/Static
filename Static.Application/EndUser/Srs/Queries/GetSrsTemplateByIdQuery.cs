using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Srs.Dtos;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Srs.Queries;

/// <summary>Returns the full detail of a single active SRS template including its section definitions.</summary>
public sealed record GetSrsTemplateByIdQuery(Guid Id) : IQuery<SrsTemplateDto>;

internal sealed class GetSrsTemplateByIdQueryHandler(
    IGenericRepository<SrsTemplate> templateRepo)
    : IQueryHandler<GetSrsTemplateByIdQuery, SrsTemplateDto>
{
    public async Task<Result<SrsTemplateDto>> Handle(
        GetSrsTemplateByIdQuery request, CancellationToken cancellationToken)
    {
        var template = await templateRepo.GetAll()
            .Where(t => t.Id == request.Id && t.IsActive && !t.IsDeleted)
            .Select(t => new SrsTemplateDto(
                t.Id,
                t.Name,
                t.Description,
                t.Methodology,
                t.Methodology.ToString(),
                t.SectionDefinitions
                    .Where(s => !s.IsDeleted)
                    .OrderBy(s => s.OrderIndex)
                    .Select(s => new SrsTemplateSectionDto(
                        s.Id,
                        s.Title,
                        s.SectionKey,
                        s.SampleContent,
                        s.GuidanceNotes,
                        s.OrderIndex,
                        s.IsRequired))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (template is null)
            return SrsErrors.TemplateNotFound;

        return Result<SrsTemplateDto>.From(template);
    }
}
