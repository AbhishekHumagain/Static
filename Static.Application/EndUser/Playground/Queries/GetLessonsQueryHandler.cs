using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Playground.Queries;

internal sealed class GetLessonsQueryHandler(IGenericRepository<Lesson> lessonRepo)
    : IQueryHandler<GetLessonsQuery, List<LessonSummaryDto>>
{
    public async Task<Result<List<LessonSummaryDto>>> Handle(
        GetLessonsQuery request, CancellationToken cancellationToken)
    {
        var query = lessonRepo.GetAllNoTracking();

        if (!request.IncludeUnpublished)
            query = query.Where(l => l.IsPublished);

        if (request.Category.HasValue)
            query = query.Where(l => l.Category == request.Category.Value);

        var lessons = await query
            .OrderBy(l => l.Category)
            .ThenBy(l => l.OrderIndex)
            .Select(l => new LessonSummaryDto(
                l.Id,
                l.Title,
                l.Description,
                l.Category,
                l.Category.ToString(),
                l.OrderIndex,
                l.CodeExamples.Count(e => !e.IsDeleted),
                l.GroupName,
                l.Difficulty,
                l.EstimatedMinutes,
                l.IsPublished))
            .ToListAsync(cancellationToken);

        return Result<List<LessonSummaryDto>>.From(lessons);
    }
}
