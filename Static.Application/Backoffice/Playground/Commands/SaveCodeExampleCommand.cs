using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>
/// Teacher-specific command: saves (patches) only the code and expected output of an example
/// after testing it in the playground. All other fields remain unchanged.
/// </summary>
public sealed record SaveCodeExampleCommand(
    Guid Id,
    string Code,
    string? ExpectedOutput) : ICommand;

public sealed class SaveCodeExampleCommandValidator : AbstractValidator<SaveCodeExampleCommand>
{
    public SaveCodeExampleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10_000);
    }
}
