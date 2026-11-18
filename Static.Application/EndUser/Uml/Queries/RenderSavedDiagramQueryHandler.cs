using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.Common.Interfaces;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Uml.Queries;

internal sealed class RenderSavedDiagramQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo,
    IPlantUmlService plantUml)
    : IQueryHandler<RenderSavedDiagramQuery, string>
{
    public async Task<Result<string>> Handle(
        RenderSavedDiagramQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var diagram = await diagramRepo.GetAllNoTracking()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (diagram is null)
            return UmlErrors.DiagramNotFound;

        var canAccess = diagram.OwnerId == userId || (diagram.IsPublished && diagram.IsTeacherContent);
        if (!canAccess)
            return UmlErrors.DiagramNotFound;

        var svg = await plantUml.RenderToSvgAsync(diagram.Content, cancellationToken);
        if (svg is null)
            return UmlErrors.RenderFailed;

        return Result<string>.From(svg);
    }
}
