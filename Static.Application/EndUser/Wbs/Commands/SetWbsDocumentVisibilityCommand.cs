using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>
/// Toggles the published state of a WBS document.
/// Only the owner can call this, and only when the document was created by a teacher.
/// Students' documents can never be published (IsTeacherContent = false).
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

        if (!doc.IsTeacherContent)
            return WbsErrors.Forbidden; // only teacher content can be published

        doc.IsPublished = request.IsPublished;
        documentRepo.Update(doc);

        return Result.Success();
    }
}
