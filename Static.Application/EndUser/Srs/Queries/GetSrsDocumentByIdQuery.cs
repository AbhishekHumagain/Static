using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Srs.Dtos;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Srs.Queries;

/// <summary>Returns the full detail of a single SRS document including its ordered sections.</summary>
public sealed record GetSrsDocumentByIdQuery(Guid Id) : IQuery<SrsDocumentDto>;

internal sealed class GetSrsDocumentByIdQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : IQueryHandler<GetSrsDocumentByIdQuery, SrsDocumentDto>
{
    public async Task<Result<SrsDocumentDto>> Handle(
        GetSrsDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var doc = await documentRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .Select(d => new
            {
                d.Id,
                d.Title,
                d.Description,
                d.Methodology,
                d.Status,
                d.Version,
                d.OwnerId,
                d.TemplateId,
                d.IsPublished,
                d.IsTeacherContent,
                d.CreationTime,
                d.LastModificationTime,
                Sections = d.Sections
                    .Where(s => !s.IsDeleted)
                    .OrderBy(s => s.OrderIndex)
                    .Select(s => new SrsSectionDto(
                        s.Id,
                        s.DocumentId,
                        s.Title,
                        s.Content,
                        s.SectionKey,
                        s.OrderIndex,
                        s.IsRequired,
                        s.CreationTime,
                        s.LastModificationTime))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null)
            return SrsErrors.DocumentNotFound;

        // Accessible if: own item  OR  published teacher content
        var canAccess = doc.OwnerId == userId || (doc.IsPublished && doc.IsTeacherContent);
        if (!canAccess)
            return SrsErrors.DocumentNotFound; // 404 — don't leak existence

        return Result<SrsDocumentDto>.From(new SrsDocumentDto(
            doc.Id,
            doc.Title,
            doc.Description,
            doc.Methodology,
            doc.Methodology.ToString(),
            doc.Status,
            doc.Status.ToString(),
            doc.Version,
            doc.OwnerId,
            doc.TemplateId,
            doc.IsPublished,
            doc.IsTeacherContent,
            doc.Sections,
            doc.CreationTime,
            doc.LastModificationTime));
    }
}
