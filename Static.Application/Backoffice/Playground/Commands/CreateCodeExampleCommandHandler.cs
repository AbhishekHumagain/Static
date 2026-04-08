using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

internal sealed class CreateCodeExampleCommandHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<CodeExample> exampleRepo)
    : ICommandHandler<CreateCodeExampleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateCodeExampleCommand request, CancellationToken cancellationToken)
    {
        var lessonExists = await lessonRepo.AnyAsync(l => l.Id == request.LessonId, cancellationToken);
        if (!lessonExists)
            return PlaygroundErrors.LessonNotFound;

        var example = new CodeExample
        {
            Id = Guid.NewGuid(),
            LessonId = request.LessonId,
            Title = request.Title,
            Description = request.Description,
            Code = request.Code,
            Language = request.Language,
            ExpectedOutput = request.ExpectedOutput,
            OrderIndex = request.OrderIndex,
            IsEditable = request.IsEditable
        };

        await exampleRepo.InsertAsync(example, cancellationToken);
        return Result<Guid>.From(example.Id);
    }
}
