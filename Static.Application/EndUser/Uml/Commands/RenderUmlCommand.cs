using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.EndUser.Uml.Commands;

/// <summary>
/// Render PlantUML text to SVG without persisting a diagram.
/// Returns the raw SVG string.
/// </summary>
public sealed record RenderUmlCommand(string Content) : ICommand<string>;

public sealed class RenderUmlCommandValidator : AbstractValidator<RenderUmlCommand>
{
    public RenderUmlCommandValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(50_000)
            .WithMessage("PlantUML content must not be empty and cannot exceed 50,000 characters.");
    }
}
