using FluentValidation;
using Static.Application.EndUser.Playground.Dtos;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>
/// Returns a single lesson with its content blocks, code examples, challenges and quiz.
/// <paramref name="AsTeacher"/> includes unpublished lessons, challenge solutions and quiz answers.
/// </summary>
public sealed record GetLessonByIdQuery(Guid LessonId, bool AsTeacher = false) : IQuery<LessonDetailDto>;

public sealed class GetLessonByIdQueryValidator : AbstractValidator<GetLessonByIdQuery>
{
    public GetLessonByIdQueryValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
    }
}
