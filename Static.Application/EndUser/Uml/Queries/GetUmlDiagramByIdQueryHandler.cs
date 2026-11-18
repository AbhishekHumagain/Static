using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Uml.Dtos;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Uml.Queries;

internal sealed class GetUmlDiagramByIdQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo)
    : IQueryHandler<GetUmlDiagramByIdQuery, UmlDiagramDto>
{
    public async Task<Result<UmlDiagramDto>> Handle(
        GetUmlDiagramByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var diagram = await diagramRepo.GetAllNoTracking()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (diagram is null)
            return UmlErrors.DiagramNotFound;

        // Accessible if: own item  OR  published teacher content
        var canAccess = diagram.OwnerId == userId || (diagram.IsPublished && diagram.IsTeacherContent);
        if (!canAccess)
            return UmlErrors.DiagramNotFound; // return 404 — don't leak existence

        return Result<UmlDiagramDto>.From(new UmlDiagramDto(
            diagram.Id,
            diagram.Title,
            diagram.Description,
            diagram.Content,
            diagram.DiagramType,
            diagram.OwnerId,
            diagram.IsPublished,
            diagram.IsTeacherContent,
            diagram.CreationTime,
            diagram.LastModificationTime));
    }
}
