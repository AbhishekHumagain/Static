using System.Text;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Srs.Queries;

/// <summary>Exports an SRS document as a formatted Markdown string.</summary>
public sealed record ExportSrsDocumentQuery(Guid Id) : IQuery<string>;

internal sealed class ExportSrsDocumentQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : IQueryHandler<ExportSrsDocumentQuery, string>
{
    public async Task<Result<string>> Handle(
        ExportSrsDocumentQuery request, CancellationToken cancellationToken)
    {
        var doc = await documentRepo.GetAllNoTracking()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .Select(d => new
            {
                d.Title,
                d.Description,
                d.Version,
                d.Status,
                d.Methodology,
                d.OwnerId,
                d.IsPublished,
                d.IsTeacherContent,
                Sections = d.Sections
                    .Where(s => !s.IsDeleted)
                    .OrderBy(s => s.OrderIndex)
                    .Select(s => new { s.Title, s.Content })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null)
            return SrsErrors.DocumentNotFound;

        // The same rule as opening it: the owner, or anyone once a teacher has published it.
        // Being able to read a document but not export it made no sense.
        if (doc.OwnerId != currentUser.UserId && !(doc.IsPublished && doc.IsTeacherContent))
            return SrsErrors.DocumentNotFound;

        var sb = new StringBuilder();
        sb.AppendLine($"# {doc.Title}");
        sb.AppendLine();
        sb.AppendLine($"**Version:** {doc.Version} | **Status:** {doc.Status} | **Methodology:** {doc.Methodology}");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(doc.Description))
        {
            sb.AppendLine($"**Description:** {doc.Description}");
            sb.AppendLine();
        }
        sb.AppendLine("---");

        foreach (var section in doc.Sections)
        {
            sb.AppendLine();
            sb.AppendLine($"## {section.Title}");
            sb.AppendLine();
            sb.AppendLine(section.Content);
            sb.AppendLine();
            sb.AppendLine("---");
        }

        return Result<string>.From(sb.ToString());
    }
}
