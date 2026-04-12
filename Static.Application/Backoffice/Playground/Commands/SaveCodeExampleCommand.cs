using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>
/// Teacher command: saves the code of an example after testing.
/// The API automatically runs the code and stores the output as ExpectedOutput —
/// teachers do not need to provide it manually.
/// </summary>
public sealed record SaveCodeExampleCommand(
    Guid Id,
    string Code) : ICommand<SaveCodeExampleResult>;

public sealed record SaveCodeExampleResult(
    string Code,
    string ExpectedOutput,
    bool ExecutionSuccess,
    int ExitCode);

public sealed class SaveCodeExampleCommandValidator : AbstractValidator<SaveCodeExampleCommand>
{
    public SaveCodeExampleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10_000);
    }
}
