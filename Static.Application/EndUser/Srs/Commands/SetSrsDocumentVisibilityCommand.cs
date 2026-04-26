using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>
/// Toggles the published state of an SRS document.
/// Only the owner can call this, and only when the document was created by a teacher.
/// Students' documents can never be published (IsTeacherContent = false).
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

        if (!doc.IsTeacherContent)
            return SrsErrors.Forbidden; // only teacher content can be published

        doc.IsPublished = request.IsPublished;
        documentRepo.Update(doc);

        return Result.Success();
    }
}
