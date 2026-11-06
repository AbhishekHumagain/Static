using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

internal sealed class CreateLessonCommandHandler(IGenericRepository<Lesson> lessonRepo)
    : ICommandHandler<CreateLessonCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = new Lesson
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            OrderIndex = request.OrderIndex,
            IsPublished = request.IsPublished,
            Difficulty = request.Difficulty,
            EstimatedMinutes = request.EstimatedMinutes,
            GroupName = string.IsNullOrWhiteSpace(request.GroupName) ? null : request.GroupName
        };

        await lessonRepo.InsertAsync(lesson, cancellationToken);
        return Result<Guid>.From(lesson.Id);
    }
}
