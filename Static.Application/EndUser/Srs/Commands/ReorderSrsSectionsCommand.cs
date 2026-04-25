using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Describes the desired new order index for a single section.</summary>
public sealed record SectionOrderItem(Guid SectionId, int NewOrderIndex);

/// <summary>Reorders the sections of an SRS document by applying a batch of new order indices.</summary>
public sealed record ReorderSrsSectionsCommand(
    Guid                   DocumentId,
    List<SectionOrderItem> SectionOrders) : ICommand<bool>;

internal sealed class ReorderSrsSectionsCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo,
    IGenericRepository<SrsSection> sectionRepo)
    : ICommandHandler<ReorderSrsSectionsCommand, bool>
{
    public async Task<Result<bool>> Handle(
        ReorderSrsSectionsCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        var sections = await sectionRepo.GetAll()
            .Where(s => s.DocumentId == request.DocumentId && !s.IsDeleted)
            .ToListAsync(cancellationToken);

        var orderMap = request.SectionOrders
            .ToDictionary(o => o.SectionId, o => o.NewOrderIndex);

        foreach (var section in sections)
        {
            if (orderMap.TryGetValue(section.Id, out var newIndex))
            {
                section.OrderIndex = newIndex;
                sectionRepo.Update(section);
            }
        }

        return Result<bool>.From(true);
    }
}
