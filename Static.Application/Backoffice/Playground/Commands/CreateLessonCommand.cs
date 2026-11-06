using FluentValidation;
using Static.Domain.Enums;
using Static.MediatR.Command;

namespace Static.Application.Backoffice.Playground.Commands;

public sealed record CreateLessonCommand(
    string Title,
    string Description,
    LessonCategory Category,
    int OrderIndex,
    bool IsPublished = false,
    string Difficulty = "Beginner",
    int EstimatedMinutes = 10,
    string? GroupName = null) : ICommand<Guid>;

public sealed class CreateLessonCommandValidator : AbstractValidator<CreateLessonCommand>
{
    public CreateLessonCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Difficulty).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EstimatedMinutes).InclusiveBetween(1, 600);
        RuleFor(x => x.GroupName).MaximumLength(100);
    }
}
