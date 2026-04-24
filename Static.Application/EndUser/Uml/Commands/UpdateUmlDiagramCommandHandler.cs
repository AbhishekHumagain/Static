using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Uml.Commands;

internal sealed class UpdateUmlDiagramCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo)
    : ICommandHandler<UpdateUmlDiagramCommand, Guid>
{
    public async Task<Result<Guid>> Handle(UpdateUmlDiagramCommand request, CancellationToken cancellationToken)
    {
        var diagram = await diagramRepo.GetAsync(request.Id, cancellationToken: cancellationToken);
        if (diagram is null)
            return UmlErrors.DiagramNotFound;

        if (diagram.OwnerId != currentUser.UserId)
            return UmlErrors.Forbidden;

        diagram.Title       = request.Title;
        diagram.Description = request.Description;
        diagram.Content     = request.Content;
        diagram.DiagramType = request.DiagramType;

        diagramRepo.Update(diagram);
        return Result<Guid>.From(diagram.Id);
    }
}
