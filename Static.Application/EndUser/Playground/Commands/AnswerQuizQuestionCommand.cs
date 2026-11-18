using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Playground.Dtos;
using Static.Application.EndUser.Playground.Progress;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Enums;

namespace Static.Application.EndUser.Playground.Commands;

/// <summary>
/// Checks a quiz answer, saves it to the user's lesson progress, and reveals the correct
/// option plus the explanation. Teachers and administrators can also use drafts.
/// </summary>
public sealed record AnswerQuizQuestionCommand(
    Guid QuestionId,
    int SelectedOptionIndex) : ICommand<QuizAnswerResultDto>;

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
    IGenericRepository<LessonProgress> progressRepo,
    INotificationPublisher notifications)
    : ICommandHandler<AnswerQuizQuestionCommand, QuizAnswerResultDto>
{
    public async Task<Result<QuizAnswerResultDto>> Handle(
        AnswerQuizQuestionCommand request, CancellationToken cancellationToken)
    {
        // Staff may use lessons that are still drafts; decided here, from who is asking,
        // rather than trusted from whoever sent the request.
        var includeDrafts = currentUser.IsStaff;

        var question = await questionRepo.GetAllNoTracking()
            .Where(q => q.Id == request.QuestionId && (includeDrafts || q.Lesson.IsPublished))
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

        var isCorrect = request.SelectedOptionIndex == question.CorrectOptionIndex;

        // Only worth checking the whole quiz when this answer was itself right.
        if (isCorrect)
            await NotifyIfQuizPassedAsync(question.LessonId, answers, cancellationToken);

        return Result<QuizAnswerResultDto>.From(new QuizAnswerResultDto(
            question.Id,
            isCorrect,
            question.CorrectOptionIndex,
            question.Explanation));
    }

    /// <summary>
    /// Notifies once the user has every question in the lesson right.
    /// <para>
    /// Re-answering an already-complete quiz would notify again; the quiz can also be
    /// reset. Treated as acceptable — the alternative is another stored flag, and a
    /// duplicate "well done" is cheap compared with the complexity.
    /// </para>
    /// </summary>
    private async Task NotifyIfQuizPassedAsync(
        Guid lessonId, Dictionary<Guid, int> answers, CancellationToken ct)
    {
        var questions = await questionRepo.GetAllNoTracking()
            .Where(q => q.LessonId == lessonId)
            .Select(q => new { q.Id, q.CorrectOptionIndex, LessonTitle = q.Lesson.Title })
            .ToListAsync(ct);

        if (questions.Count == 0) return;

        var allCorrect = questions.All(q =>
            answers.TryGetValue(q.Id, out var chosen) && chosen == q.CorrectOptionIndex);

        if (!allCorrect) return;

        await notifications.PublishAsync(
            NotificationMessage.For(
                currentUser.UserId,
                NotificationType.QuizPassed,
                $"Quiz passed: {questions[0].LessonTitle}",
                "You answered every question correctly.",
                link: "/playground"),
            ct);
    }
}
