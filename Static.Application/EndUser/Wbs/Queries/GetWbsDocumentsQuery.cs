using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Wbs.Dtos;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Queries;

/// <summary>
/// Returns all WBS documents visible to the current user:
///   • Documents the user owns (published or not).
///   • Published documents created by a teacher (read-only for the viewer).
/// </summary>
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
            .Where(d => !d.IsDeleted &&
                        (d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent)))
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
                d.OwnerId,
                d.TemplateId,
                d.IsPublished,
                d.IsTeacherContent,
                d.CreationTime,
                d.LastModificationTime))
            .ToListAsync(cancellationToken);

        return Result<List<WbsDocumentSummaryDto>>.From(list);
    }
}
