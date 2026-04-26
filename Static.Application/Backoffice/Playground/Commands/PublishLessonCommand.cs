using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>
/// Publishes or un-publishes a lesson so students can (or can no longer) see it.
/// Only teachers and superadmins may call this (enforced at the controller level via role auth).
/// </summary>
public sealed record PublishLessonCommand(Guid Id, bool IsPublished) : ICommand;

internal sealed class PublishLessonCommandHandler(IGenericRepository<Lesson> lessonRepo)
    : ICommandHandler<PublishLessonCommand>
{
    public async Task<Result> Handle(
        PublishLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await lessonRepo.GetAll()
            .Where(l => l.Id == request.Id && !l.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        lesson.IsPublished = request.IsPublished;
        lessonRepo.Update(lesson);

        return Result.Success();
    }
}
