using FluentValidation;
using Static.MediatR.Command;

namespace Static.Application.EndUser.Uml.Commands;

/// <summary>Update an existing UML diagram owned by the authenticated user.</summary>
public sealed record UpdateUmlDiagramCommand(
    Guid   Id,
    string Title,
    string Description,
    string Content,
    string DiagramType) : ICommand<Guid>;

public sealed class UpdateUmlDiagramCommandValidator : AbstractValidator<UpdateUmlDiagramCommand>
{
    public UpdateUmlDiagramCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(50_000);
        RuleFor(x => x.DiagramType).NotEmpty().MaximumLength(50);
    }
}
