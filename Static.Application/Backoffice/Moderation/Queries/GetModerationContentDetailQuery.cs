using Microsoft.EntityFrameworkCore;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Moderation.Queries;

/// <summary>
/// One piece of content with a plain-text preview of what is in it, so an administrator
/// can see what they are about to unpublish or delete. Works on unpublished content and
/// on content the administrator does not own, which the ordinary read endpoints refuse.
/// </summary>
public sealed record GetModerationContentDetailQuery(ModerationFeature Feature, Guid Id)
    : IQuery<ModerationContentDetailDto>;

internal sealed class GetModerationContentDetailQueryHandler(
    ModerationSources sources,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<SrsSection> srsSectionRepo,
    IGenericRepository<WbsNode> wbsNodeRepo,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<CodeExample> codeExampleRepo,
    IGenericRepository<LessonContentBlock> contentBlockRepo)
    : IQueryHandler<GetModerationContentDetailQuery, ModerationContentDetailDto>
{
    public async Task<Result<ModerationContentDetailDto>> Handle(
        GetModerationContentDetailQuery request, CancellationToken cancellationToken)
    {
        var row = await sources.Query(request.Feature)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (row is null)
            return ModerationErrors.ContentNotFound;

        var item = (await sources.ToDtosAsync([(request.Feature, row)], cancellationToken))[0];

        var sections = request.Feature switch
        {
            ModerationFeature.Uml        => await UmlAsync(request.Id, cancellationToken),
            ModerationFeature.Srs        => await SrsAsync(request.Id, cancellationToken),
            ModerationFeature.Wbs        => await WbsAsync(request.Id, cancellationToken),
            ModerationFeature.Playground => await LessonAsync(request.Id, cancellationToken),
            _                            => []
        };

        return Result<ModerationContentDetailDto>.From(new ModerationContentDetailDto(item, sections));
    }

    private async Task<List<ModerationPreviewSectionDto>> UmlAsync(Guid id, CancellationToken ct)
    {
        var diagram = await umlRepo.GetAllNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new { d.DiagramType, d.Content })
            .FirstAsync(ct);

        return
        [
            new($"PlantUML source ({diagram.DiagramType})", ModerationText.Clip(diagram.Content), 0, IsCode: true)
        ];
    }

    private async Task<List<ModerationPreviewSectionDto>> SrsAsync(Guid id, CancellationToken ct)
    {
        var sections = await srsSectionRepo.GetAllNoTracking()
            .Where(s => s.DocumentId == id)
            .OrderBy(s => s.OrderIndex)
            .Select(s => new { s.Title, s.Content })
            .ToListAsync(ct);

        return sections
            .Select(s => new ModerationPreviewSectionDto(
                string.IsNullOrWhiteSpace(s.Title) ? "Untitled section" : s.Title,
                ModerationText.FromHtml(s.Content), 0, IsCode: false))
            .ToList();
    }

    /// <summary>The node tree flattened depth-first, each node carrying its depth.</summary>
    private async Task<List<ModerationPreviewSectionDto>> WbsAsync(Guid id, CancellationToken ct)
    {
        var nodes = await wbsNodeRepo.GetAllNoTracking()
            .Where(n => n.DocumentId == id)
            .Select(n => new { n.Id, n.ParentNodeId, n.Title, n.Description, n.WbsCode, n.OrderIndex })
            .ToListAsync(ct);

        var known = nodes.Select(n => n.Id).ToHashSet();
        var children = nodes
            // A node whose parent was deleted is shown at the top rather than dropped.
            .ToLookup(n => n.ParentNodeId is { } parent && known.Contains(parent) ? parent : Guid.Empty);

        var outline = new List<ModerationPreviewSectionDto>();
        var visited = new HashSet<Guid>();

        void Walk(Guid parent, int level)
        {
            foreach (var node in children[parent].OrderBy(n => n.OrderIndex))
            {
                // Guards against a cycle in stored parent links.
                if (!visited.Add(node.Id)) continue;

                outline.Add(new ModerationPreviewSectionDto(
                    $"{node.WbsCode} {node.Title}".Trim(),
                    ModerationText.Clip(node.Description), level, IsCode: false));

                Walk(node.Id, level + 1);
            }
        }

        Walk(Guid.Empty, 0);
        return outline;
    }

    private async Task<List<ModerationPreviewSectionDto>> LessonAsync(Guid id, CancellationToken ct)
    {
        var lesson = await lessonRepo.GetAllNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new { l.Category, l.Difficulty, l.EstimatedMinutes, l.GroupName })
            .FirstAsync(ct);

        var blocks = await contentBlockRepo.GetAllNoTracking()
            .Where(b => b.LessonId == id)
            .OrderBy(b => b.Step).ThenBy(b => b.OrderIndex)
            .Select(b => new { b.Step, b.BlockType, b.Title })
            .ToListAsync(ct);

        var examples = await codeExampleRepo.GetAllNoTracking()
            .Where(e => e.LessonId == id)
            .OrderBy(e => e.OrderIndex)
            .Select(e => new { e.Title, e.Language, e.Code })
            .ToListAsync(ct);

        var about = string.Join(" · ", new[]
        {
            lesson.Category.ToString(),
            lesson.GroupName,
            lesson.Difficulty,
            $"{lesson.EstimatedMinutes} min"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        var sections = new List<ModerationPreviewSectionDto> { new("About this lesson", about, 0, IsCode: false) };

        if (blocks.Count > 0)
            sections.Add(new("Content blocks",
                string.Join("\n", blocks.Select(b =>
                    $"{b.Step}: {(string.IsNullOrWhiteSpace(b.Title) ? b.BlockType.ToString() : b.Title)}")),
                0, IsCode: false));

        sections.AddRange(examples.Select(e => new ModerationPreviewSectionDto(
            $"Code example: {e.Title} ({e.Language})", ModerationText.Clip(e.Code), 0, IsCode: true)));

        return sections;
    }
}
