using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>
/// Toggles the published state of an SRS document.
/// Only the owner can call this, and only a teacher or administrator: a student's
/// document can never be published. Publishing marks the document as staff content.
/// </summary>
public sealed record SetSrsDocumentVisibilityCommand(Guid Id, bool IsPublished) : ICommand;

internal sealed class SetSrsDocumentVisibilityCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : ICommandHandler<SetSrsDocumentVisibilityCommand>
{
    public async Task<Result> Handle(
        SetSrsDocumentVisibilityCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var doc = await documentRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null || doc.OwnerId != userId)
            return SrsErrors.DocumentNotFound; // 404 — don't leak existence

        // Whether the caller may publish is their role now, not only the flag stored
        // when the document was created: documents created while the role lookup read
        // just the first role claim were all saved as non-staff content.
        if (!doc.IsTeacherContent)
        {
            if (!currentUser.IsStaff)
                return SrsErrors.Forbidden; // students' work can never be published

            doc.IsTeacherContent = true;
        }

        doc.IsPublished = request.IsPublished;
        documentRepo.Update(doc);

        return Result.Success();
    }
}
