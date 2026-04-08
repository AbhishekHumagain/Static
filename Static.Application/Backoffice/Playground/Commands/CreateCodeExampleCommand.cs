using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.Backoffice.Playground.Commands;

public sealed record CreateCodeExampleCommand(
    Guid LessonId,
    string Title,
    string Description,
    string Code,
    string Language,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable = true) : ICommand<Guid>;

public sealed class CreateCodeExampleCommandValidator : AbstractValidator<CreateCodeExampleCommand>
{
    public CreateCodeExampleCommandValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.Language).NotEmpty().MaximumLength(50);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}
