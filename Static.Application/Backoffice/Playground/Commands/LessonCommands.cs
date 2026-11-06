using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

// ── Update ────────────────────────────────────────────────────────────────────

/// <summary>Updates a lesson's header fields (title, description, difficulty, duration, order).</summary>
public sealed record UpdateLessonCommand(
    Guid Id,
    string Title,
    string Description,
    string Difficulty,
    int EstimatedMinutes,
    int OrderIndex,
    string? GroupName = null) : ICommand;

public sealed class UpdateLessonCommandValidator : AbstractValidator<UpdateLessonCommand>
{
    public UpdateLessonCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Difficulty).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EstimatedMinutes).InclusiveBetween(1, 600);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x.GroupName).MaximumLength(100);
    }
}

internal sealed class UpdateLessonCommandHandler(IGenericRepository<Lesson> lessonRepo)
    : ICommandHandler<UpdateLessonCommand>
{
    public async Task<Result> Handle(UpdateLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await lessonRepo.GetAll()
            .FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        lesson.Title            = request.Title;
        lesson.Description      = request.Description;
        lesson.Difficulty       = request.Difficulty;
        lesson.EstimatedMinutes = request.EstimatedMinutes;
        lesson.OrderIndex       = request.OrderIndex;
        lesson.GroupName        = string.IsNullOrWhiteSpace(request.GroupName) ? null : request.GroupName;

        lessonRepo.Update(lesson);
        return Result.Success();
    }
}

// ── Delete ────────────────────────────────────────────────────────────────────

/// <summary>Soft-deletes a lesson.</summary>
public sealed record DeleteLessonCommand(Guid Id) : ICommand;

internal sealed class DeleteLessonCommandHandler(IGenericRepository<Lesson> lessonRepo)
    : ICommandHandler<DeleteLessonCommand>
{
    public async Task<Result> Handle(DeleteLessonCommand request, CancellationToken cancellationToken)
    {
        if (!await lessonRepo.AnyAsync(l => l.Id == request.Id, cancellationToken))
            return PlaygroundErrors.LessonNotFound;

        await lessonRepo.DeleteAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}
