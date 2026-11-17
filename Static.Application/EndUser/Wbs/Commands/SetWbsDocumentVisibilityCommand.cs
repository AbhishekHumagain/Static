using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>
/// Toggles the published state of a WBS document.
/// Only the owner can call this, and only a teacher or administrator: a student's
/// document can never be published. Publishing marks the document as staff content.
/// </summary>
public sealed record SetWbsDocumentVisibilityCommand(Guid Id, bool IsPublished) : ICommand;

internal sealed class SetWbsDocumentVisibilityCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : ICommandHandler<SetWbsDocumentVisibilityCommand>
{
    public async Task<Result> Handle(
        SetWbsDocumentVisibilityCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var doc = await documentRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null || doc.OwnerId != userId)
            return WbsErrors.DocumentNotFound; // 404 — don't leak existence

        // Whether the caller may publish is their role now, not only the flag stored
        // when the document was created: documents created while the role lookup read
        // just the first role claim were all saved as non-staff content.
        if (!doc.IsTeacherContent)
        {
            if (!currentUser.IsStaff)
                return WbsErrors.Forbidden; // students' work can never be published

            doc.IsTeacherContent = true;
        }

        doc.IsPublished = request.IsPublished;
        documentRepo.Update(doc);

        return Result.Success();
    }
}
