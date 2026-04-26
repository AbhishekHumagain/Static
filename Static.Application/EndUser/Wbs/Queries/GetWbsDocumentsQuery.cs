using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Wbs.Dtos;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>Returns all WBS documents owned by the current user (summary — no node content).</summary>
public sealed record GetWbsDocumentsQuery : IQuery<List<WbsDocumentSummaryDto>>;

internal sealed class GetWbsDocumentsQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : IQueryHandler<GetWbsDocumentsQuery, List<WbsDocumentSummaryDto>>
{
    public async Task<Result<List<WbsDocumentSummaryDto>>> Handle(
        GetWbsDocumentsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var list = await documentRepo.GetAll()
            .Where(d => d.OwnerId == userId && !d.IsDeleted)
            .OrderByDescending(d => d.LastModificationTime ?? d.CreationTime)
            .Select(d => new WbsDocumentSummaryDto(
                d.Id,
                d.Title,
                d.Description,
                d.Methodology,
                d.Methodology.ToString(),
                d.Status,
                d.Status.ToString(),
                d.Version,
                d.Nodes.Count(n => !n.IsDeleted),
                d.TemplateId,
                d.CreationTime,
                d.LastModificationTime))
            .ToListAsync(cancellationToken);

        return Result<List<WbsDocumentSummaryDto>>.From(list);
    }
}
