using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Uml.Dtos;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Uml.Queries;

internal sealed class GetUmlDiagramsQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo)
    : IQueryHandler<GetUmlDiagramsQuery, List<UmlDiagramSummaryDto>>
{
    public async Task<Result<List<UmlDiagramSummaryDto>>> Handle(
        GetUmlDiagramsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        // Own items (any visibility) + published teacher items (visible to everyone)
        var diagrams = await diagramRepo.GetAll()
            .Where(d => d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent))
            .OrderByDescending(d => d.LastModificationTime ?? d.CreationTime)
            .Select(d => new UmlDiagramSummaryDto(
                d.Id,
                d.Title,
                d.Description,
                d.DiagramType,
                d.IsPublished,
                d.IsTeacherContent,
                d.OwnerId,
                d.CreationTime,
                d.LastModificationTime))
            .ToListAsync(cancellationToken);

        return Result<List<UmlDiagramSummaryDto>>.From(diagrams);
    }
}
