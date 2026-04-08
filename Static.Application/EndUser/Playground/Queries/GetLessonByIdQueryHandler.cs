using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Playground.Queries;

internal sealed class GetLessonByIdQueryHandler(IGenericRepository<Lesson> lessonRepo)
    : IQueryHandler<GetLessonByIdQuery, LessonDetailDto>
{
    public async Task<Result<LessonDetailDto>> Handle(
        GetLessonByIdQuery request, CancellationToken cancellationToken)
    {
        var lesson = await lessonRepo.GetAll()
            .Where(l => l.Id == request.LessonId && l.IsPublished)
            .Select(l => new LessonDetailDto(
                l.Id,
                l.Title,
                l.Description,
                l.Category,
                l.Category.ToString(),
                l.OrderIndex,
                l.CodeExamples
                    .Where(e => !e.IsDeleted)
                    .OrderBy(e => e.OrderIndex)
                    .Select(e => new CodeExampleDto(
                        e.Id,
                        e.LessonId,
                        e.Title,
                        e.Description,
                        e.Code,
                        e.Language,
                        e.ExpectedOutput,
                        e.OrderIndex,
                        e.IsEditable))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        return Result<LessonDetailDto>.From(lesson);
    }
}
