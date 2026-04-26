using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Soft-deletes a WBS document and all its nodes.</summary>
public sealed record DeleteWbsDocumentCommand(Guid Id) : ICommand<bool>;

internal sealed class DeleteWbsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : ICommandHandler<DeleteWbsDocumentCommand, bool>
{
    public async Task<Result<bool>> Handle(
        DeleteWbsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        await documentRepo.DeleteAsync(request.Id, cancellationToken);
        return Result<bool>.From(true);
    }
}
