using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

// ── Create ────────────────────────────────────────────────────────────────────

public sealed record CreateQuizQuestionCommand(
    Guid LessonId,
    string Question,
    string? CodeSnippet,
    List<string> Options,
    int CorrectOptionIndex,
    string Explanation,
    int OrderIndex) : ICommand<Guid>;

public sealed class CreateQuizQuestionCommandValidator : AbstractValidator<CreateQuizQuestionCommand>
{
    public CreateQuizQuestionCommandValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
        RuleFor(x => x.Question).NotEmpty().MaximumLength(1_000);
        RuleFor(x => x.CodeSnippet).MaximumLength(5_000);
        RuleFor(x => x.Options).NotNull().Must(o => o.Count is >= 2 and <= 6)
            .WithMessage("A question needs between 2 and 6 options.");
        RuleForEach(x => x.Options).NotEmpty().MaximumLength(500);
        RuleFor(x => x.CorrectOptionIndex)
            .GreaterThanOrEqualTo(0)
            .LessThan(x => x.Options == null ? 0 : x.Options.Count)
            .WithMessage("CorrectOptionIndex must point to one of the options.");
        RuleFor(x => x.Explanation).NotEmpty().MaximumLength(2_000);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CreateQuizQuestionCommandHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<QuizQuestion> questionRepo)
    : ICommandHandler<CreateQuizQuestionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateQuizQuestionCommand request, CancellationToken cancellationToken)
    {
        if (!await lessonRepo.AnyAsync(l => l.Id == request.LessonId, cancellationToken))
            return PlaygroundErrors.LessonNotFound;

        var question = new QuizQuestion
        {
            Id                 = Guid.NewGuid(),
            LessonId           = request.LessonId,
            Question           = request.Question,
            CodeSnippet        = string.IsNullOrWhiteSpace(request.CodeSnippet) ? null : request.CodeSnippet,
            Options            = PlaygroundJson.Serialize(request.Options),
            CorrectOptionIndex = request.CorrectOptionIndex,
            Explanation        = request.Explanation,
            OrderIndex         = request.OrderIndex
        };

        await questionRepo.InsertAsync(question, cancellationToken);
        return Result<Guid>.From(question.Id);
    }
}

// ── Update ────────────────────────────────────────────────────────────────────

public sealed record UpdateQuizQuestionCommand(
    Guid Id,
    string Question,
    string? CodeSnippet,
    List<string> Options,
    int CorrectOptionIndex,
    string Explanation,
    int OrderIndex) : ICommand;

public sealed class UpdateQuizQuestionCommandValidator : AbstractValidator<UpdateQuizQuestionCommand>
{
    public UpdateQuizQuestionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Question).NotEmpty().MaximumLength(1_000);
        RuleFor(x => x.CodeSnippet).MaximumLength(5_000);
        RuleFor(x => x.Options).NotNull().Must(o => o.Count is >= 2 and <= 6)
            .WithMessage("A question needs between 2 and 6 options.");
        RuleForEach(x => x.Options).NotEmpty().MaximumLength(500);
        RuleFor(x => x.CorrectOptionIndex)
            .GreaterThanOrEqualTo(0)
            .LessThan(x => x.Options == null ? 0 : x.Options.Count)
            .WithMessage("CorrectOptionIndex must point to one of the options.");
        RuleFor(x => x.Explanation).NotEmpty().MaximumLength(2_000);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class UpdateQuizQuestionCommandHandler(IGenericRepository<QuizQuestion> questionRepo)
    : ICommandHandler<UpdateQuizQuestionCommand>
{
    public async Task<Result> Handle(UpdateQuizQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await questionRepo.GetAll()
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken);

        if (question is null)
            return PlaygroundErrors.QuizQuestionNotFound;

        question.Question           = request.Question;
        question.CodeSnippet        = string.IsNullOrWhiteSpace(request.CodeSnippet) ? null : request.CodeSnippet;
        question.Options            = PlaygroundJson.Serialize(request.Options);
        question.CorrectOptionIndex = request.CorrectOptionIndex;
        question.Explanation        = request.Explanation;
        question.OrderIndex         = request.OrderIndex;

        questionRepo.Update(question);
        return Result.Success();
    }
}

// ── Delete ────────────────────────────────────────────────────────────────────

public sealed record DeleteQuizQuestionCommand(Guid Id) : ICommand;

internal sealed class DeleteQuizQuestionCommandHandler(IGenericRepository<QuizQuestion> questionRepo)
    : ICommandHandler<DeleteQuizQuestionCommand>
{
    public async Task<Result> Handle(DeleteQuizQuestionCommand request, CancellationToken cancellationToken)
    {
        if (!await questionRepo.AnyAsync(q => q.Id == request.Id, cancellationToken))
            return PlaygroundErrors.QuizQuestionNotFound;

        await questionRepo.DeleteAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}
