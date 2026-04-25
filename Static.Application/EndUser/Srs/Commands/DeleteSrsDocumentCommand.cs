using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Soft-deletes an SRS document owned by the authenticated user.</summary>
public sealed record DeleteSrsDocumentCommand(Guid Id) : ICommand<bool>;

internal sealed class DeleteSrsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : ICommandHandler<DeleteSrsDocumentCommand, bool>
{
    public async Task<Result<bool>> Handle(
        DeleteSrsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        await documentRepo.DeleteAsync(request.Id, cancellationToken);
        return Result<bool>.From(true);
    }
}
