using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Enums;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Uml.Commands;

/// <summary>
/// Toggles the published state of a UML diagram.
/// Only the owner can call this, and only a teacher or administrator: a student's
/// diagram can never be published. Publishing marks the diagram as staff content.
/// </summary>
public sealed record SetUmlDiagramVisibilityCommand(Guid Id, bool IsPublished) : ICommand;

internal sealed class SetUmlDiagramVisibilityCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UmlDiagram> diagramRepo,
    IGenericRepository<User> userRepo,
    INotificationPublisher notifications)
    : ICommandHandler<SetUmlDiagramVisibilityCommand>
{
    public async Task<Result> Handle(
        SetUmlDiagramVisibilityCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var diagram = await diagramRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (diagram is null || diagram.OwnerId != userId)
            return UmlErrors.DiagramNotFound; // 404 — don't leak existence

        // Whether the caller may publish is their role now, not only the flag stored
        // when the document was created: documents created while the role lookup read
        // just the first role claim were all saved as non-staff content.
        if (!diagram.IsTeacherContent)
        {
            if (!currentUser.IsStaff)
                return UmlErrors.Forbidden; // students' work can never be published

            diagram.IsTeacherContent = true;
        }

        var wasPublished = diagram.IsPublished;

        diagram.IsPublished = request.IsPublished;
        diagramRepo.Update(diagram);

        // Only on the transition into published: a repeated "publish" for something that
        // already is must not notify every student again.
        if (!wasPublished && request.IsPublished)
            await notifications.PublishToStudentsAsync(
                userRepo,
                NotificationType.DocumentPublished,
                $"New UML diagram: {diagram.Title}",
                "Your teacher shared a UML diagram with you.",
                link: $"/sdlc/uml?doc={diagram.Id}",
                cancellationToken);

        return Result.Success();
    }
}
