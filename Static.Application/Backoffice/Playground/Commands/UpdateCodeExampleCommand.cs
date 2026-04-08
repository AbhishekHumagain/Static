using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.Backoffice.Playground.Commands;

public sealed record UpdateCodeExampleCommand(
    Guid Id,
    string Title,
    string Description,
    string Code,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable) : ICommand;

public sealed class UpdateCodeExampleCommandValidator : AbstractValidator<UpdateCodeExampleCommand>
{
    public UpdateCodeExampleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}
