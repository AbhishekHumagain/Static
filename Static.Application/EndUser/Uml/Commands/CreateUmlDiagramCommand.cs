using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.EndUser.Uml.Commands;

/// <summary>Save a new UML diagram for the authenticated user.</summary>
public sealed record CreateUmlDiagramCommand(
    string Title,
    string Description,
    string Content,
    string DiagramType) : ICommand<Guid>;

public sealed class CreateUmlDiagramCommandValidator : AbstractValidator<CreateUmlDiagramCommand>
{
    public CreateUmlDiagramCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(50_000);
        RuleFor(x => x.DiagramType).NotEmpty().MaximumLength(50);
    }
}
