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
        var lesson = await lessonRepo.GetAllNoTracking()
            .Where(l => l.Id == request.LessonId && (request.AsTeacher || l.IsPublished))
            .Include(l => l.CodeExamples)
            .Include(l => l.ContentBlocks)
            .Include(l => l.Challenges)
            .Include(l => l.QuizQuestions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        return Result<LessonDetailDto>.From(
            PlaygroundMapper.ToDetailDto(lesson, includeAnswers: request.AsTeacher));
    }
}
