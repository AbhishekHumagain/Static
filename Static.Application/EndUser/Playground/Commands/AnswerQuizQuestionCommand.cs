using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Playground.Dtos;
using Static.Application.EndUser.Playground.Progress;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Playground.Commands;

/// <summary>
/// Checks a quiz answer, saves it to the user's lesson progress, and reveals the correct
/// option plus the explanation. <paramref name="IncludeUnpublished"/> lets teachers use drafts.
/// </summary>
public sealed record AnswerQuizQuestionCommand(
    Guid QuestionId,
    int SelectedOptionIndex,
    bool IncludeUnpublished = false) : ICommand<QuizAnswerResultDto>;

public sealed class AnswerQuizQuestionCommandValidator : AbstractValidator<AnswerQuizQuestionCommand>
{
    public AnswerQuizQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.SelectedOptionIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class AnswerQuizQuestionCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<QuizQuestion> questionRepo,
    IGenericRepository<LessonProgress> progressRepo)
    : ICommandHandler<AnswerQuizQuestionCommand, QuizAnswerResultDto>
{
    public async Task<Result<QuizAnswerResultDto>> Handle(
        AnswerQuizQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await questionRepo.GetAllNoTracking()
            .Where(q => q.Id == request.QuestionId && (request.IncludeUnpublished || q.Lesson.IsPublished))
            .FirstOrDefaultAsync(cancellationToken);

        if (question is null)
            return PlaygroundErrors.QuizQuestionNotFound;

        var optionCount = PlaygroundJson.ParseList<string>(question.Options).Count;
        if (request.SelectedOptionIndex >= optionCount)
            return PlaygroundErrors.InvalidQuizOption;

        var progress = await LessonProgressState.GetOrCreateAsync(
            progressRepo, currentUser.UserId, question.LessonId, cancellationToken);
        var answers = LessonProgressState.Answers(progress);
        answers[question.Id] = request.SelectedOptionIndex;
        LessonProgressState.SetAnswers(progress, answers);
        LessonProgressState.MarkChanged(progressRepo, progress);

        return Result<QuizAnswerResultDto>.From(new QuizAnswerResultDto(
            question.Id,
            request.SelectedOptionIndex == question.CorrectOptionIndex,
            question.CorrectOptionIndex,
            question.Explanation));
    }
}
