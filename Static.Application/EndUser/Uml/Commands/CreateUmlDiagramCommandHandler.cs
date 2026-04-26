using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Uml.Commands;

internal sealed class CreateUmlDiagramCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo)
    : ICommandHandler<CreateUmlDiagramCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateUmlDiagramCommand request, CancellationToken cancellationToken)
    {
        var diagram = new UmlDiagram
        {
            Id               = Guid.NewGuid(),
            Title            = request.Title,
            Description      = request.Description,
            Content          = request.Content,
            DiagramType      = request.DiagramType,
            OwnerId          = currentUser.UserId,
            IsTeacherContent = currentUser.IsUserRole(StaticRole.Teacher),
            IsPublished      = false
        };

        await diagramRepo.InsertAsync(diagram, cancellationToken);
        return Result<Guid>.From(diagram.Id);
    }
}
