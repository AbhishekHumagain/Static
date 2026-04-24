using Static.MediatR.Command;

namespace Static.Application.EndUser.Uml.Commands;

/// <summary>Soft-delete a UML diagram owned by the authenticated user.</summary>
public sealed record DeleteUmlDiagramCommand(Guid Id) : ICommand<bool>;
