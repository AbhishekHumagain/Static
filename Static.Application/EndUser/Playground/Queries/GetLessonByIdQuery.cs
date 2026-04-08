using FluentValidation;
using Static.Application.EndUser.Playground.Dtos;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>Returns a single lesson with all its code examples.</summary>
public sealed record GetLessonByIdQuery(Guid LessonId) : IQuery<LessonDetailDto>;

public sealed class GetLessonByIdQueryValidator : AbstractValidator<GetLessonByIdQuery>
{
    public GetLessonByIdQueryValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
    }
}
