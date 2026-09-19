using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>Checks a student's answer and reveals the correct option plus the explanation.</summary>
public sealed record CheckQuizAnswerQuery(Guid QuestionId, int SelectedOptionIndex) : IQuery<QuizAnswerResultDto>;

public sealed class CheckQuizAnswerQueryValidator : AbstractValidator<CheckQuizAnswerQuery>
{
    public CheckQuizAnswerQueryValidator()
    {
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.SelectedOptionIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CheckQuizAnswerQueryHandler(IGenericRepository<QuizQuestion> questionRepo)
    : IQueryHandler<CheckQuizAnswerQuery, QuizAnswerResultDto>
{
    public async Task<Result<QuizAnswerResultDto>> Handle(
        CheckQuizAnswerQuery request, CancellationToken cancellationToken)
    {
        var question = await questionRepo.GetAllNoTracking()
            .Where(q => q.Id == request.QuestionId && q.Lesson.IsPublished)
            .FirstOrDefaultAsync(cancellationToken);

        if (question is null)
            return PlaygroundErrors.QuizQuestionNotFound;

        var optionCount = PlaygroundJson.ParseList<string>(question.Options).Count;
        if (request.SelectedOptionIndex >= optionCount)
            return PlaygroundErrors.InvalidQuizOption;

        return Result<QuizAnswerResultDto>.From(new QuizAnswerResultDto(
            question.Id,
            request.SelectedOptionIndex == question.CorrectOptionIndex,
            question.CorrectOptionIndex,
            question.Explanation));
    }
}
