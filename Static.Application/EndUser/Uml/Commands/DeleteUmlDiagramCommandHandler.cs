using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Uml.Commands;

internal sealed class DeleteUmlDiagramCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo)
    : ICommandHandler<DeleteUmlDiagramCommand, bool>
{
    public async Task<Result<bool>> Handle(DeleteUmlDiagramCommand request, CancellationToken cancellationToken)
    {
        var diagram = await diagramRepo.GetAsync(request.Id, cancellationToken: cancellationToken);
        if (diagram is null)
            return UmlErrors.DiagramNotFound;

        if (diagram.OwnerId != currentUser.UserId)
            return UmlErrors.Forbidden;

        await diagramRepo.DeleteAsync(request.Id, cancellationToken);
        return Result<bool>.From(true);
    }
}
