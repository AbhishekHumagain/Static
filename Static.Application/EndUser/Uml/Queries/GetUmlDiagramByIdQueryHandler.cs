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
        var diagram = await diagramRepo.GetAsync(request.Id, cancellationToken: cancellationToken);
        if (diagram is null)
            return UmlErrors.DiagramNotFound;

        if (diagram.OwnerId != currentUser.UserId)
            return UmlErrors.Forbidden;

        return Result<UmlDiagramDto>.From(new UmlDiagramDto(
            diagram.Id,
            diagram.Title,
            diagram.Description,
            diagram.Content,
            diagram.DiagramType,
            diagram.OwnerId,
            diagram.CreationTime,
            diagram.LastModificationTime));
    }
}
