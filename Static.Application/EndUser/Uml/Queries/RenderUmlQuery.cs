using FluentValidation;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Uml.Queries;

/// <summary>
/// Render PlantUML text to SVG without persisting a diagram.
/// Returns the raw SVG string.
/// </summary>
public sealed record RenderUmlQuery(string Content) : IQuery<string>;

public sealed class RenderUmlQueryValidator : AbstractValidator<RenderUmlQuery>
{
    public RenderUmlQueryValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(50_000)
            .WithMessage("PlantUML content must not be empty and cannot exceed 50,000 characters.");
    }
}
