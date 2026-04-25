using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Soft-deletes a section from an SRS document owned by the authenticated user.</summary>
public sealed record DeleteSrsSectionCommand(Guid Id, Guid DocumentId) : ICommand<bool>;

internal sealed class DeleteSrsSectionCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo,
    IGenericRepository<SrsSection> sectionRepo)
    : ICommandHandler<DeleteSrsSectionCommand, bool>
{
    public async Task<Result<bool>> Handle(
        DeleteSrsSectionCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        var section = await sectionRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (section is null || section.DocumentId != request.DocumentId)
            return SrsErrors.SectionNotFound;

        await sectionRepo.DeleteAsync(request.Id, cancellationToken);
        return Result<bool>.From(true);
    }
}
