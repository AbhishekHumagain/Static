using Static.Application.EndUser.Uml.Dtos;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Uml.Queries;

/// <summary>Returns a single diagram (full content) owned by the authenticated user.</summary>
public sealed record GetUmlDiagramByIdQuery(Guid Id) : IQuery<UmlDiagramDto>;
