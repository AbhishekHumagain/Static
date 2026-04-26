using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Srs.Dtos;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Srs.Queries;

/// <summary>
/// Returns all SRS documents visible to the current user:
///   • Documents the user owns (published or not).
///   • Published documents created by a teacher (read-only for the viewer).
/// </summary>
public sealed record GetSrsDocumentsQuery : IQuery<List<SrsDocumentSummaryDto>>;

internal sealed class GetSrsDocumentsQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : IQueryHandler<GetSrsDocumentsQuery, List<SrsDocumentSummaryDto>>
{
    public async Task<Result<List<SrsDocumentSummaryDto>>> Handle(
        GetSrsDocumentsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var documents = await documentRepo.GetAll()
            .Where(d => !d.IsDeleted &&
                        (d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent)))
            .OrderByDescending(d => d.LastModificationTime ?? d.CreationTime)
            .Select(d => new SrsDocumentSummaryDto(
                d.Id,
                d.Title,
                d.Description,
                d.Methodology,
                d.Methodology.ToString(),
                d.Status,
                d.Status.ToString(),
                d.Version,
                d.OwnerId,
                d.Sections.Count(s => !s.IsDeleted),
                d.IsPublished,
                d.IsTeacherContent,
                d.CreationTime,
                d.LastModificationTime))
            .ToListAsync(cancellationToken);

        return Result<List<SrsDocumentSummaryDto>>.From(documents);
    }
}
