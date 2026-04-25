using System.Text;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Exports an SRS document as a formatted Markdown string.</summary>
public sealed record ExportSrsDocumentCommand(Guid Id) : ICommand<string>;

internal sealed class ExportSrsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : ICommandHandler<ExportSrsDocumentCommand, string>
{
    public async Task<Result<string>> Handle(
        ExportSrsDocumentCommand request, CancellationToken cancellationToken)
    {
        var doc = await documentRepo.GetAll()
            .Where(d => d.Id == request.Id && !d.IsDeleted)
            .Select(d => new
            {
                d.Title,
                d.Description,
                d.Version,
                d.Status,
                d.Methodology,
                d.OwnerId,
                Sections = d.Sections
                    .Where(s => !s.IsDeleted)
                    .OrderBy(s => s.OrderIndex)
                    .Select(s => new { s.Title, s.Content })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null)
            return SrsErrors.DocumentNotFound;

        if (doc.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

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
