using FluentValidation;
using Static.Application.EndUser.Playground.Dtos;
using Static.MediatR.Command;

namespace Static.Application.EndUser.Playground.Commands;

/// <summary>Executes a code snippet and returns stdout/stderr via the Piston sandbox API.</summary>
public sealed record ExecuteCodeCommand(
    string Code,
    string Language = "python") : ICommand<ExecutionResultDto>;

public sealed class ExecuteCodeCommandValidator : AbstractValidator<ExecuteCodeCommand>
{
    private static readonly HashSet<string> _supported = ["python"];

    public ExecuteCodeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(10_000);

        RuleFor(x => x.Language)
            .NotEmpty()
            .Must(l => _supported.Contains(l.ToLower()))
            .WithMessage("Only 'python' is supported.");
    }
}
